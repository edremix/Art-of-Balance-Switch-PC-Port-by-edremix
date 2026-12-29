/* Art of Balance compatibility: play original RomFS music through the host mixer
   when the guest opens hwopus without sending any packets. */
#include "rt.h"
#include "opus.h"

#define AOB_TITLE_ID 0x01008ec006be2000ULL
#define TRACK_HEADER_SIZE 48
#define MAX_TRACK_BYTES (8u << 20)
#define MAX_PACKET_FRAMES 5760

static SRWLOCK music_lock = SRWLOCK_INIT;
static float music_gain=1.0f;
static struct {
  OpusDecoder* decoder;
  u8* packets;
  size_t size, offset;
  unsigned loop_start, loop_end, skip, position;
  unsigned packet_frame, packet_frames, decoder_delay;
  i16 samples[MAX_PACKET_FRAMES * 2];
  char name[32];
  int native_active, logged;
} music;

static u32 le32(const u8* p){
  return (u32)p[0] | (u32)p[1]<<8 | (u32)p[2]<<16 | (u32)p[3]<<24;
}

static u32 be32(const u8* p){
  return (u32)p[0]<<24 | (u32)p[1]<<16 | (u32)p[2]<<8 | (u32)p[3];
}

static int background_track(const char* name){
  return !strcmp(name,"menu.opus") || !strcmp(name,"levelselection.opus") ||
         !strcmp(name,"challenge.opus") || !strcmp(name,"credits.opus") ||
         (!strncmp(name,"ingame",6) && name[6]>='1' && name[6]<='8' && !strcmp(name+7,".opus"));
}

void aob_music_set_volume(const char* value){
  char* end;
  float gain=strtof(value,&end);
  if(end!=value && gain>=0.f && gain<=1.f) music_gain=gain;
}

static void reset_track(unsigned position){
  opus_decoder_ctl(music.decoder,OPUS_RESET_STATE);
  music.offset=0;
  music.packet_frame=0;
  music.packet_frames=0;
  music.position=position;
  music.skip=music.decoder_delay+position;
}

void aob_music_load(const char* path, const u8* data, u64 size){
  if(g_title_id!=AOB_TITLE_ID || strncmp(path,"/audio/",7) ||
     size<TRACK_HEADER_SIZE || size>MAX_TRACK_BYTES) return;
  const char* name=path+7;
  if(!background_track(name)) return;
  /* The tracks wrap a Nintendo Opus header with two little-endian loop positions. */
  if(le32(data+8)!=0x80000001 || data[17]!=2 || le32(data+20)!=48000 ||
     le32(data+24)!=32 || le32(data+40)!=0x80000004) return;
  u32 bytes=le32(data+44), start=le32(data), end=le32(data+4), delay=le32(data+36);
  if(bytes<8 || bytes>size-TRACK_HEADER_SIZE || delay>MAX_PACKET_FRAMES ||
     (end && (start>=end || end>48000u*600u))) return;
  u8* packets=malloc(bytes);
  if(!packets) return;
  memcpy(packets,data+TRACK_HEADER_SIZE,bytes);
  AcquireSRWLockExclusive(&music_lock);
  if(!music.native_active && !music.decoder) music.decoder=opus_decoder_create(48000,2,NULL);
  if(!music.native_active && music.decoder){
    free(music.packets);
    music.packets=packets;
    packets=NULL;
    music.size=bytes;
    music.loop_start=start;
    music.loop_end=end;
    music.decoder_delay=delay;
    music.logged=0;
    snprintf(music.name,sizeof music.name,"%s",name);
    reset_track(0);
    LOG("audio: background stream %s queued, loop %u..%u\n",name,start,end);
  }
  ReleaseSRWLockExclusive(&music_lock);
  free(packets);
}

void aob_music_native_packet(void){
  if(g_title_id!=AOB_TITLE_ID) return;
  AcquireSRWLockExclusive(&music_lock);
  if(!music.native_active){
    music.native_active=1;
    free(music.packets);
    music.packets=NULL;
    if(music.decoder) opus_decoder_destroy(music.decoder);
    music.decoder=NULL;
  }
  ReleaseSRWLockExclusive(&music_lock);
}

static int decode_packet(void){
  size_t left=music.size-music.offset;
  if(left<8) return 0;
  const u8* packet=music.packets+music.offset;
  u32 size=be32(packet);
  if(!size || size>left-8) return 0;
  int frames=opus_decode(music.decoder,packet+8,(opus_int32)size,music.samples,MAX_PACKET_FRAMES,0);
  if(frames<=0) return 0;
  music.offset+=size+8;
  music.packet_frame=0;
  music.packet_frames=(unsigned)frames;
  return 1;
}

int aob_music_mix(float* pcm, unsigned frames){
  if(g_title_id!=AOB_TITLE_ID) return 0;
  float peak=0.f;
  AcquireSRWLockExclusive(&music_lock);
  for(unsigned frame=0;frame<frames && music.packets;){
    if(music.loop_end && music.position>=music.loop_end) reset_track(music.loop_start);
    if(music.packet_frame==music.packet_frames && !decode_packet()){
      if(!music.loop_end || music.skip){ /* EOF of one-shot music, or a truncated loop. */
        free(music.packets);
        music.packets=NULL;
        break;
      }
      reset_track(music.loop_start);
      continue;
    }
    if(music.skip){
      unsigned count=music.packet_frames-music.packet_frame;
      if(count>music.skip) count=music.skip;
      music.skip-=count;
      music.packet_frame+=count;
      continue;
    }
    const i16* sample=music.samples+2*music.packet_frame++;
    float ramp=music.position<960 ? music.position/960.f : 1.f;
    for(unsigned ch=0;ch<2;ch++){
      float value=sample[ch]*(music_gain/32768.f)*ramp;
      pcm[2*frame+ch]+=value;
      float magnitude=value<0.f ? -value : value;
      if(magnitude>peak) peak=magnitude;
    }
    frame++;
    music.position++;
  }
  if(!music.logged && peak>0.001f){
    music.logged=1;
    LOG("audio: background stream %s mixed into stereo PCM, peak %.4f\n",music.name,(double)peak);
  }
  ReleaseSRWLockExclusive(&music_lock);
  return peak>0.001f;
}
