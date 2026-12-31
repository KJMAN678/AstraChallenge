#import <AppKit/AppKit.h>
#include <cmath>
#include <initializer_list>
// The game's emblem is redrawn at each icon size, in the same ochre and teal as the square.
static NSColor* tint(int c) {
    return [NSColor colorWithSRGBRed:((c>>16)&255)/255. green:((c>>8)&255)/255. blue:(c&255)/255. alpha:1];
}
static void draw(int pixels,NSString* path) {
    NSBitmapImageRep* rep=[[NSBitmapImageRep alloc] initWithBitmapDataPlanes:nil pixelsWide:pixels pixelsHigh:pixels
        bitsPerSample:8 samplesPerPixel:4 hasAlpha:YES isPlanar:NO colorSpaceName:NSDeviceRGBColorSpace bytesPerRow:0 bitsPerPixel:0];
    auto context=[NSGraphicsContext graphicsContextWithBitmapImageRep:rep];
    [NSGraphicsContext saveGraphicsState]; [NSGraphicsContext setCurrentContext:context];
    CGContextScaleCTM(context.CGContext,pixels/1024.,pixels/1024.);
    auto pathRect=[NSBezierPath bezierPathWithRoundedRect:NSMakeRect(75,74,874,874) xRadius:193 yRadius:193];
    {
        [NSGraphicsContext saveGraphicsState];
        auto shadow=[NSShadow new];shadow.shadowBlurRadius=pixels*.024;shadow.shadowOffset=NSMakeSize(0,-pixels*.012);
        shadow.shadowColor=[NSColor colorWithWhite:0 alpha:.30];[shadow set];
        [tint(0x092735) setFill];[pathRect fill];[NSGraphicsContext restoreGraphicsState];
    }
    [pathRect addClip];
    auto grad=[[NSGradient alloc] initWithStartingColor:tint(0x0d2633) endingColor:tint(0x3d8078)];
    [grad drawInBezierPath:pathRect angle:58];
    auto poly=[](int color,std::initializer_list<NSPoint> pts) {
        auto p=[NSBezierPath bezierPath]; [p moveToPoint:*pts.begin()];for(auto v:pts)[p lineToPoint:v];
        [p closePath];[tint(color) setFill];[p fill];
    };
    auto oval=[](int color,double x,double y,double r){
        [tint(color) setFill];[[NSBezierPath bezierPathWithOvalInRect:NSMakeRect(x-r,y-r,r*2,r*2)] fill];
    };
    oval(0xffd888,512,504,308);
    oval(0x346a6b,564,535,287);
    poly(0x243e4b,{{0,78},{0,142},{162,328},{229,249},{362,417},{651,214},{771,388},{816,332},{984,494},{1030,36}});
    poly(0x112c35,{{0,76},{0,232},{158,184},{279,306},{405,191},{510,267},{754,124},{877,252},{1024,209},{1024,25}});
    poly(0xde7048,{{258,638},{461,770},{512,894},{558,777},{759,638},{558,708},{421,693}});
    poly(0xa73f35,{{513,891},{559,774},{759,638},{513,690}});
    poly(0x5a3634,{{258,638},{512,698},{760,638},{735,612},{512,643},{285,613}});
    poly(0xffdc91,{{298,624},{355,633},{355,292},{298,245}});
    poly(0xc87c43,{{355,633},{378,635},{378,304},{355,292}});
    poly(0xe29c56,{{669,628},{727,618},{727,250},{669,289}});
    poly(0x995439,{{647,628},{669,628},{669,289},{647,299}});
    poly(0x884435,{{215,182},{305,286},{724,286},{811,182}});
    poly(0xe47844,{{215,182},{305,286},{491,286},{409,182}});
    poly(0xfda558,{{295,276},{729,276},{714,309},{311,309}});
    poly(0xc57938,{{495,647},{528,647},{528,585},{495,585}});
    oval(0xfda855,512,373,36);
    poly(0xf6ac46,{{387,384},{422,430},{442,551},{474,589},{522,604},{572,576},{591,530},{602,429},{636,384}});
    poly(0xffdf80,{{387,384},{422,430},{442,551},{474,589},{522,604},{492,557},{482,433},{458,384}});
    poly(0xb75c32,{{545,588},{572,576},{591,530},{602,429},{636,384},{567,384}});
    poly(0xffea9b,{{380,384},{394,406},{630,406},{645,384}});
    for(auto v: {NSMakePoint(172,692),NSMakePoint(773,776),NSMakePoint(842,660)}) {
        double x=v.x,y=v.y,s=x>800?19:33;
        poly(0xffe6a9,{{x-s,y},{x-s*.23,y+s*.23},{x,y+s*1.4},{x+s*.23,y+s*.23},
                       {x+s,y},{x+s*.23,y-s*.23},{x,y-s*1.4},{x-s*.23,y-s*.23}});
    }
    [NSGraphicsContext restoreGraphicsState];
    [[rep representationUsingType:NSBitmapImageFileTypePNG properties:@{}]writeToFile:path atomically:YES];
}
int main(int argc,const char** argv) {
    @autoreleasepool {
        if(argc<2)return 1;
        for(int w: {16,32,128,256,512})for(int s:{1,2})
            draw(w*s,[NSString stringWithFormat:@"%s/icon_%dx%d%@.png",argv[1],w,w,s==1?@"":@"@2x"]);
        return 0;
    }
}
