// A dedicated, output-only graph. Diagnostic runs use the same players and
// mixer with manual rendering, without opening the user's audio output.
#import <AVFoundation/AVFoundation.h>
#include <algorithm>
#include <cmath>

namespace {
constexpr int Tracks = 4;
constexpr int Rate = 48000;
constexpr int Block = 4096;
AVAudioEngine *engine;
AVAudioPlayerNode *players[Tracks];
AVAudioPCMBuffer *clips[Tracks], *scratch;
id observer;
bool scheduled[Tracks], offline, silentDevice, rebuild;

void disconnect() {
    if (observer) [NSNotificationCenter.defaultCenter removeObserver:observer];
    observer = nil;
    [engine stop];
    for (int i=0;i<Tracks;i++) {
        [players[i] stop];
        players[i] = nil;
        scheduled[i] = false;
    }
    engine = nil;
    scratch = nil;
}
bool startGraph() {
    disconnect();
    rebuild = false;
    engine = [AVAudioEngine new];
    NSError *error = nil;
    AVAudioFormat *format = clips[0].format;
    AVAudioMixerNode *mixer = engine.mainMixerNode;
    if (silentDevice) mixer.outputVolume = 0;
    for (int i=0;i<Tracks;i++) {
        if (!clips[i]) return false;
        auto player = [AVAudioPlayerNode new];
        player.volume = 0;
        [engine attachNode:player];
        [engine connect:player to:mixer format:format];
        players[i] = player;
    }
    if (offline) {
        if (![engine enableManualRenderingMode:AVAudioEngineManualRenderingModeOffline
                                      format:format maximumFrameCount:Block error:&error]) {
            NSLog(@"Offline audio: %@",error);
            return false;
        }
        scratch = [[AVAudioPCMBuffer alloc] initWithPCMFormat:format frameCapacity:Block];
    } else {
        // Route changes (headphones, Bluetooth, etc.) can stop the audio graph.
        // Reconnect on the next frame, outside the audio callback.
        observer = [NSNotificationCenter.defaultCenter
            addObserverForName:AVAudioEngineConfigurationChangeNotification object:engine
            queue:NSOperationQueue.mainQueue usingBlock:^(NSNotification *event) {
                if (engine == event.object) rebuild = true;
            }];
    }
    [engine prepare];
    if (![engine startAndReturnError:&error]) {
        NSLog(@"Audio output: %@", error);
        return false;
    }
    return true;
}

bool start() {
    // A missing output device or audio component must not take the game down.
    @try {
        return startGraph();
    } @catch (NSException *e) {
        NSLog(@"Audio unavailable: %@",e.reason);
        return false;
    }
}
}

extern "C" int musicTrack(int index,const float *stereo,int frames) {
    @autoreleasepool {
        if (index<0 || index>=Tracks || !stereo || frames<=0) return 0;
        auto format = [[AVAudioFormat alloc] initStandardFormatWithSampleRate:Rate channels:2];
        auto clip = [[AVAudioPCMBuffer alloc] initWithPCMFormat:format frameCapacity:frames];
        if (!clip) return 0;
        clip.frameLength = frames;
        float *left = clip.floatChannelData[0], *right = clip.floatChannelData[1];
        for (int i=0;i<frames;i++) {
            left[i] = stereo[2*i];
            right[i] = stereo[2*i+1];
        }
        clips[index] = clip;
        return 1;
    }
}

extern "C" int musicStart(int test) {
    @autoreleasepool {
        offline = test==1;
        silentDevice = test==2;
        return start();
    }
}

extern "C" int musicApply(const float *gains,int current) {
    @autoreleasepool {
      @try {
        if (rebuild && !start()) return 0;
        if (!engine.running) return 0;
        for (int i=0;i<Tracks;i++) {
            auto player = players[i];
            player.volume = gains[i];
            if (gains[i]>0) {
                if (!scheduled[i]) {
                    [player scheduleBuffer:clips[i] atTime:nil options:AVAudioPlayerNodeBufferLoops
                         completionHandler:nil];
                    scheduled[i] = true;
                }
                if (!player.playing) [player play];
            } else if (i==3 && current!=i && scheduled[i]) {
                // Each fight starts on the first beat. Other cues resume in place.
                [player stop];
                scheduled[i] = false;
            } else if (player.playing) {
                [player pause];
            }
        }
        return 1;
      } @catch (NSException *e) {
        // A route can disappear between checking the graph and scheduling.
        // Keep Objective-C exceptions on this side of the managed boundary.
        NSLog(@"Audio route: %@",e.reason);
        rebuild = true;
        return 0;
      }
    }
}

extern "C" void musicClose() {
    @autoreleasepool {
        disconnect();
        for (int i=0;i<Tracks;i++) clips[i] = nil;
    }
}

// Return the quieter channel's peak so a lost stereo channel fails the test.
// In silence mode either channel must be quiet.
extern "C" float musicMeasure(int frames,int silent) {
    @autoreleasepool {
        if (!offline || !engine.running || frames<=0) return -1;
        float peak[2]={};
        while (frames>0) {
            int count = std::min(frames,Block);
            NSError *error = nil;
            auto status = [engine renderOffline:count toBuffer:scratch error:&error];
            if (status!=AVAudioEngineManualRenderingStatusSuccess || scratch.frameLength!=count) return -1;
            for (int c=0;c<2;c++) {
                const float *pcm = scratch.floatChannelData[c];
                for (int n=0;n<count;n++) {
                    if (!std::isfinite(pcm[n])) return -1;
                    peak[c] = std::max(peak[c],std::abs(pcm[n]));
                }
            }
            frames -= count;
        }
        return silent ? std::max(peak[0],peak[1]) : std::min(peak[0],peak[1]);
    }
}

extern "C" long long musicPosition(int index) {
    if (index<0 || index>=Tracks) return 0;
    auto player = players[index];
    AVAudioTime *now = player.lastRenderTime;
    return now ? [player playerTimeForNodeTime:now].sampleTime : 0;
}
