// Native Metal host for the shared simulation, including headless render checks.
// Build with Apple command line tools, no third-party rendering engine.
#import <AppKit/AppKit.h>
#import <MetalKit/MetalKit.h>
#import <QuartzCore/QuartzCore.h>
#include <vector>
#include <cmath>
#include <algorithm>
#include <mach/mach.h>

typedef void (*FrameCallback)(double, int, int);
typedef void (*InputCallback)(int,float,float,float,int);
static FrameCallback Frame;
static InputCallback Input;
static id<MTLDevice> device;
struct Mesh { id<MTLBuffer> v,i; NSUInteger count; };
struct Instance {int mesh,flags; float transform[8],brightness;};
static std::vector<Mesh> shapes;
static std::vector<Instance> instances,flares;
static float camera[64];
static NSString* const ns(const char *s){return s? [NSString stringWithUTF8String:s]:@"";}
extern "C" int addShape(const void* vertices,int size,const int *triangles,int n)
{
    id<MTLBuffer> v=[device newBufferWithBytes:vertices length:size options:MTLResourceStorageModeShared];
    id<MTLBuffer> i=[device newBufferWithBytes:triangles length:n*4 options:MTLResourceStorageModeShared];
    shapes.push_back({v,i,(NSUInteger)n});return (int)shapes.size()-1;
}
extern "C" void clearShapes(){shapes.clear();}
extern "C" void displayShapes(const float* cam,const Instance* pieces,int n)
{
    memcpy(camera,cam,sizeof(camera));
    // Draw additive light after opaque depth is complete. The separate list
    // keeps it out of the shadow map, regardless of actor creation order.
    instances.clear();flares.clear();
    for(int j=0;j<n;j++)(pieces[j].flags==2?flares:instances).push_back(pieces[j]);
}
struct OverlayCommand {
    int kind,rgb;
    float alpha,x,y,w,h,r;
    int size,align;
    NSString *text;
};
static std::vector<OverlayCommand> overlay;
static bool hadOverlay=false;
static float uiScale=1;
extern "C" void scaleHUD(float scale){uiScale=scale;}
extern "C" void submitUI(int kind,int color,float opacity,float x,float y,float w,float h,float radius,
                         int size,int align,const char* text)
{
    overlay.push_back({kind,color,opacity,x,y,w,h,radius,size,align,ns(text)});
}
static NSColor* colorOf(int rgb,float a)
{
    return [NSColor colorWithSRGBRed:((rgb>>16)&255)/255.0 green:((rgb>>8)&255)/255.0 blue:(rgb&255)/255.0 alpha:a];
}
static void paintUI()
{
    [NSGraphicsContext saveGraphicsState];
    CGContextScaleCTM(NSGraphicsContext.currentContext.CGContext,uiScale,uiScale);
    for(const auto& c : overlay)
    {
        NSColor *color=colorOf(c.rgb,c.alpha);
        NSRect r=NSMakeRect(c.x,c.y,c.w,c.h);
        if(c.kind==0)
        {
            [color setFill];
            [[NSBezierPath bezierPathWithRoundedRect:r xRadius:c.r yRadius:c.r] fill];
        } else if(c.kind==1) {
            NSMutableParagraphStyle *style=[NSMutableParagraphStyle new];
            style.alignment=c.align==1?NSTextAlignmentCenter:(c.align==2?NSTextAlignmentRight:NSTextAlignmentLeft);
            style.lineBreakMode=NSLineBreakByTruncatingTail;
            NSFont *font=[NSFont fontWithName:c.r>=2?@"HiraMinProN-W6":(c.r>0?@"HiraginoSans-W6":@"HiraginoSans-W4") size:c.size];
            if(!font)font=[NSFont systemFontOfSize:c.size weight:c.r?NSFontWeightSemibold:NSFontWeightRegular];
            NSDictionary *attrs=@{NSForegroundColorAttributeName:color,NSFontAttributeName:font,NSParagraphStyleAttributeName:style};
            NSSize s=[c.text sizeWithAttributes:attrs];
            r.origin.y+=round((c.h-s.height)*.5);
            r.size.height=s.height+2;
            [c.text drawInRect:r withAttributes:attrs];
        } else if(c.kind==2) {
            [color setFill];[[NSBezierPath bezierPathWithOvalInRect:r] fill];
        } else if(c.kind==3) {
            [color setStroke];
            NSBezierPath* path=[NSBezierPath bezierPath];
            [path moveToPoint:NSMakePoint(c.x,c.y)];[path lineToPoint:NSMakePoint(c.w,c.h)];
            path.lineWidth=c.r;path.lineCapStyle=NSLineCapStyleRound;[path stroke];
        }
    }
    [NSGraphicsContext restoreGraphicsState];
}
@interface LuneOverlay : NSView @end
@implementation LuneOverlay
-(BOOL)isFlipped{return YES;}
-(BOOL)isOpaque{return NO;}
-(NSView*)hitTest:(NSPoint)p{return nil;}
-(void)drawRect:(NSRect)r {
    [[NSColor clearColor] set];NSRectFillUsingOperation(r,NSCompositingOperationClear);paintUI();
}
@end

static id<MTLTexture> texture(MTLPixelFormat pf,NSUInteger w,NSUInteger h,NSUInteger samples,
                            MTLTextureUsage usage,MTLStorageMode storage=MTLStorageModePrivate)
{
    auto d=[MTLTextureDescriptor texture2DDescriptorWithPixelFormat:pf width:w height:h mipmapped:NO];
    d.usage=usage;d.storageMode=storage;
    if(samples>1){d.textureType=MTLTextureType2DMultisample;d.sampleCount=samples;}
    return [device newTextureWithDescriptor:d];
}
static id<MTLCommandQueue> queue;
static id<MTLRenderPipelineState> mainPipeline,shadowPipeline,flarePipeline;
static id<MTLDepthStencilState> depthState,readOnlyDepth;
static id<MTLTexture> depth,multi,shadowMap;
static const MTLPixelFormat OutputFormat=MTLPixelFormatBGRA8Unorm;
static int samples;
static bool setup(NSString *path)
{
    NSError* err=nil;
    NSString *source=[NSString stringWithContentsOfFile:path encoding:NSUTF8StringEncoding error:&err];
    if(!source){NSLog(@"Failed to read shader: %@",err);return false;}
    device=MTLCreateSystemDefaultDevice();
    if(!device){NSLog(@"No Metal device");return false;}
    samples=[device supportsTextureSampleCount:4]?4:1;
    queue=[device newCommandQueue];
    id<MTLLibrary> lib=[device newLibraryWithSource:source options:nil error:&err];
    if(!lib){NSLog(@"Shader: %@",err);return false;}
    auto d=[MTLRenderPipelineDescriptor new];
    d.depthAttachmentPixelFormat=MTLPixelFormatDepth32Float;
    d.vertexFunction=[lib newFunctionWithName:@"shadowVert"];
    shadowPipeline=[device newRenderPipelineStateWithDescriptor:d error:&err];
    if(!shadowPipeline){NSLog(@"Shadow: %@",err);return false;}
    d.vertexFunction=[lib newFunctionWithName:@"shapeVert"];
    d.fragmentFunction=[lib newFunctionWithName:@"shapeFrag"];
    d.rasterSampleCount=samples;
    auto a=d.colorAttachments[0];
    a.pixelFormat=OutputFormat;a.blendingEnabled=YES;
    a.sourceRGBBlendFactor=MTLBlendFactorSourceAlpha;
    a.destinationRGBBlendFactor=MTLBlendFactorOneMinusSourceAlpha;
    a.sourceAlphaBlendFactor=MTLBlendFactorOne;
    a.destinationAlphaBlendFactor=MTLBlendFactorOneMinusSourceAlpha;
    mainPipeline=[device newRenderPipelineStateWithDescriptor:d error:&err];
    if(!mainPipeline){NSLog(@"Main: %@",err);return false;}
    d.fragmentFunction=[lib newFunctionWithName:@"flareFrag"];
    a.sourceRGBBlendFactor=MTLBlendFactorOne;
    a.destinationRGBBlendFactor=MTLBlendFactorOne;
    flarePipeline=[device newRenderPipelineStateWithDescriptor:d error:&err];
    if(!flarePipeline){NSLog(@"Light: %@",err);return false;}
    auto depthDescriptor=[MTLDepthStencilDescriptor new];
    depthDescriptor.depthCompareFunction=MTLCompareFunctionLessEqual;
    depthDescriptor.depthWriteEnabled=YES;
    depthState=[device newDepthStencilStateWithDescriptor:depthDescriptor];
    depthDescriptor.depthWriteEnabled=NO;
    readOnlyDepth=[device newDepthStencilStateWithDescriptor:depthDescriptor];
    shadowMap=texture(MTLPixelFormatDepth32Float,3072,3072,1,MTLTextureUsageRenderTarget|MTLTextureUsageShaderRead);
    return true;
}
static void pass(id<MTLCommandBuffer> cmd,id<MTLTexture> out,bool sun)
{
    MTLRenderPassDescriptor *desc=[MTLRenderPassDescriptor renderPassDescriptor];
    desc.depthAttachment.texture=sun?shadowMap:depth;
    desc.depthAttachment.loadAction=MTLLoadActionClear;
    desc.depthAttachment.clearDepth=1;
    desc.depthAttachment.storeAction=sun?MTLStoreActionStore:MTLStoreActionDontCare;
    if(!sun){
        auto a=desc.colorAttachments[0];
        a.texture=samples==1?out:multi;
        a.loadAction=MTLLoadActionClear;
        a.clearColor=MTLClearColorMake(.76,.81,.78,1);
        a.storeAction=samples==1?MTLStoreActionStore:MTLStoreActionMultisampleResolve;
        if(samples>1)a.resolveTexture=out;
    }
    auto enc=[cmd renderCommandEncoderWithDescriptor:desc];
    [enc setRenderPipelineState:sun?shadowPipeline:mainPipeline];
    [enc setDepthStencilState:depthState];
    [enc setVertexBytes:camera length:sizeof(camera) atIndex:1];
    if(sun){
        [enc setDepthBias:.12f slopeScale:1.3f clamp:.0015f];
    }else{
        [enc setFragmentBytes:camera length:sizeof(camera) atIndex:1];
        [enc setFragmentTexture:shadowMap atIndex:0];
    }
    auto draw=[&](const Instance& part){
        auto& m=shapes[part.mesh];
        [enc setVertexBuffer:m.v offset:0 atIndex:0];
        [enc setVertexBytes:part.transform length:32 atIndex:2];
        [enc drawIndexedPrimitives:MTLPrimitiveTypeTriangle indexCount:m.count indexType:MTLIndexTypeUInt32 indexBuffer:m.i indexBufferOffset:0];
    };
    for(auto& part:instances)if(!sun || part.flags==1)draw(part);
    if(!sun && !flares.empty()){
        [enc setRenderPipelineState:flarePipeline];
        [enc setDepthStencilState:readOnlyDepth];
        for(auto& part:flares){
            [enc setFragmentBytes:&part.brightness length:sizeof(float) atIndex:2];
            draw(part);
        }
    }
    [enc endEncoding];
}
static id<MTLCommandBuffer> render(id<MTLTexture> out)
{
    if(depth.width!=out.width || depth.height!=out.height)
    {
        depth=texture(MTLPixelFormatDepth32Float,out.width,out.height,samples,MTLTextureUsageRenderTarget);
        if(samples>1)multi=texture(OutputFormat,out.width,out.height,samples,MTLTextureUsageRenderTarget);
    }
    auto cmd=[queue commandBuffer];pass(cmd,out,true);pass(cmd,out,false);
    return cmd;
}
static void update(double delta,int width,int height)
{
    overlay.clear();
    Frame(delta,width,height);
}
static bool snapshot(int w,int h,NSString *output)
{
    auto target=texture(OutputFormat,w,h,1,MTLTextureUsageRenderTarget,MTLStorageModeShared);
    auto cmd=render(target);
    [cmd commit];[cmd waitUntilCompleted];
    if(cmd.error){NSLog(@"Metal: %@",cmd.error);return false;}
    NSBitmapImageRep *bmp=[[NSBitmapImageRep alloc] initWithBitmapDataPlanes:nullptr pixelsWide:w pixelsHigh:h bitsPerSample:8
        samplesPerPixel:4 hasAlpha:YES isPlanar:NO colorSpaceName:NSDeviceRGBColorSpace bytesPerRow:w*4 bitsPerPixel:32];
    [target getBytes:bmp.bitmapData bytesPerRow:w*4 fromRegion:MTLRegionMake2D(0,0,w,h) mipmapLevel:0];
    unsigned char* pixels=bmp.bitmapData;
    for(int i=0;i<w*h;i++)std::swap(pixels[i*4],pixels[i*4+2]);
    [NSGraphicsContext saveGraphicsState];
    NSGraphicsContext* ctx=[NSGraphicsContext graphicsContextWithBitmapImageRep:bmp];
    CGContextTranslateCTM(ctx.CGContext,0,h);CGContextScaleCTM(ctx.CGContext,1,-1);
    [NSGraphicsContext setCurrentContext:[NSGraphicsContext graphicsContextWithCGContext:ctx.CGContext flipped:YES]];
    paintUI();[NSGraphicsContext restoreGraphicsState];
    return [[bmp representationUsingType:NSBitmapImageFileTypePNG properties:@{}] writeToFile:output atomically:YES];
}
static int liveProbe=0;
static int generationFrames=0;
static double startedAt=0;
static bool finished=false;
static int benchmark(int w,int h,int n) {
    std::vector<double> times,gpu,host;
    auto out=texture(OutputFormat,w,h,1,MTLTextureUsageRenderTarget,MTLStorageModePrivate);
    for(int i=0;i<n+16;i++)
    {
        @autoreleasepool {
            double start=CACurrentMediaTime();
            update(i==0?0:1.0/60.0,w,h);
            auto cmd=render(out);
            [cmd commit];
            double submitted=CACurrentMediaTime();
            [cmd waitUntilCompleted];
            if(cmd.error){NSLog(@"Metal: %@",cmd.error);return 3;}
            if(i>=16){
                times.push_back((CACurrentMediaTime()-start)*1e3);
                gpu.push_back((cmd.GPUEndTime-cmd.GPUStartTime)*1e3);
                host.push_back((submitted-start)*1e3);
            }
        }
    }
    auto percentile=[](std::vector<double>& v,double k){std::sort(v.begin(),v.end());return v[(int)((v.size()-1)*k)];};
    task_vm_info_data_t info={};mach_msg_type_number_t size=TASK_VM_INFO_COUNT;
    task_info(mach_task_self(),TASK_VM_INFO,(task_info_t)&info,&size);
    printf("Metal • %s, %dx%d, %d frames, %dx MSAA, serial median %.3f ms, p95 %.3f ms, CPU submit p50 %.3f ms, GPU p50 %.3f ms, %.1f MiB physical footprint\n",
      device.name.UTF8String,w,h,n,samples,percentile(times,.5),percentile(times,.95),percentile(host,.5),percentile(gpu,.5),info.phys_footprint/1048576.);
    return 0;
}

@interface LuneView : MTKView <MTKViewDelegate,NSWindowDelegate,NSApplicationDelegate>
@property LuneOverlay* hud;
@property double previous;
@end
@implementation LuneView
-(BOOL)isFlipped{return YES;}
-(BOOL)acceptsFirstResponder{return YES;}
-(BOOL)acceptsFirstMouse:(NSEvent*)event{return YES;}
-(void)mtkView:(MTKView*)view drawableSizeWillChange:(CGSize)size{}
-(void)drawInMTKView:(MTKView*)view
{
    @autoreleasepool {
        auto drawable=view.currentDrawable;
        if(!drawable || view.bounds.size.width<16 || view.bounds.size.height<16)return;
        double now=CACurrentMediaTime();
        update(self.previous>0?fmin(.20,now-self.previous):0,(int)view.bounds.size.width,(int)view.bounds.size.height);
        self.previous=now;
        auto cmd=render(drawable.texture);[cmd presentDrawable:drawable];[cmd commit];
        if(hadOverlay || !overlay.empty())self.hud.needsDisplay=YES;
        hadOverlay=!overlay.empty();
        if(liveProbe>0)
        {
            if(!startedAt)startedAt=now;
            if(!finished && ++generationFrames>=liveProbe)
            {
                finished=true;
                [cmd waitUntilCompleted];
                printf("Mac window • %dx%d, %d frames in %.3fs, %zu visible meshes, %zu UI commands, %s\n",
                    (int)view.drawableSize.width,(int)view.drawableSize.height,generationFrames,now-startedAt,instances.size(),overlay.size(),
                    cmd.error?"GPU ERROR":"OK");
                fflush(stdout);
                dispatch_async(dispatch_get_main_queue(),^{[NSApp terminate:nil];});
            }
        }
    }
}
-(void)send:(int)kind event:(NSEvent*)e{
    NSPoint p=[self convertPoint:e.locationInWindow fromView:nil];
    Input(kind,p.x,p.y,0,(e.modifierFlags&NSEventModifierFlagControl)!=0);
}
-(void)mouseMoved:(NSEvent*)e{[self send:0 event:e];}
-(void)mouseDragged:(NSEvent*)e{[self send:0 event:e];}
-(void)rightMouseDragged:(NSEvent*)e{[self send:0 event:e];}
-(void)mouseDown:(NSEvent*)e{[self send:(e.modifierFlags&NSEventModifierFlagControl)?3:1 event:e];}
-(void)mouseUp:(NSEvent*)e{[self send:2 event:e];}
-(void)rightMouseDown:(NSEvent*)e{[self send:3 event:e];}
-(void)scrollWheel:(NSEvent*)e{
    NSPoint p=[self convertPoint:e.locationInWindow fromView:nil];
    Input(4,p.x,p.y,e.scrollingDeltaY*(e.hasPreciseScrollingDeltas?.06f:1),0);
}
-(void)keyDown:(NSEvent*)e{
    if(e.isARepeat)return;
    NSString *ch=e.charactersIgnoringModifiers.lowercaseString;
    if(e.modifierFlags & (NSEventModifierFlagCommand|NSEventModifierFlagControl|NSEventModifierFlagOption))return;
    if(ch.length>0)Input(5,0,0,0,[ch characterAtIndex:0]);
}
-(void)windowWillClose:(NSNotification*)notification {
    [NSApp terminate:nil];
}
-(void)applicationWillTerminate:(NSNotification*)notification {
    Input(6,0,0,0,0);
}
@end

extern "C" int startLune(const char* shaderPath,int w,int h,const char* path,int probe,int samplesToMeasure,FrameCallback step,InputCallback input)
{
    @autoreleasepool {
        Frame=step;Input=input;
        if(!setup(ns(shaderPath)))return 2;
        if(samplesToMeasure>0)return benchmark(w,h,samplesToMeasure);
        liveProbe=probe;
        if(path && path[0])
        {
            update(0,w,h);
            return snapshot(w,h,ns(path))?0:3;
        }
        [NSApplication sharedApplication];
        [NSApp setActivationPolicy:NSApplicationActivationPolicyRegular];
        auto bar=[NSMenu new];
        auto menu=[NSMenu new];
        auto item=[NSMenuItem new];[bar addItem:item];[bar setSubmenu:menu forItem:item];
        [menu addItemWithTitle:@"鐘の町リュネを終了" action:@selector(terminate:) keyEquivalent:@"q"];
        NSApp.mainMenu=bar;
        NSRect area=NSScreen.mainScreen.visibleFrame;
        auto rect=NSMakeRect(0,0,MIN(w,area.size.width*.94),MIN(h,area.size.height*.9));
        NSWindow *window=[[NSWindow alloc] initWithContentRect:rect
            styleMask:NSWindowStyleMaskTitled|NSWindowStyleMaskClosable|NSWindowStyleMaskResizable|NSWindowStyleMaskMiniaturizable
            backing:NSBackingStoreBuffered defer:NO];
        window.title=@"鐘の町リュネ";
        window.acceptsMouseMovedEvents=YES;
        window.contentMinSize=NSMakeSize(800,530);
        window.releasedWhenClosed=NO;
        window.appearance=[NSAppearance appearanceNamed:NSAppearanceNameDarkAqua];
        LuneView *view=[[LuneView alloc] initWithFrame:rect device:device];
        view.preferredFramesPerSecond=60;view.colorPixelFormat=OutputFormat;
        view.delegate=view;
        window.contentView=view;window.delegate=view;NSApp.delegate=view;
        view.hud=[[LuneOverlay alloc] initWithFrame:view.bounds];
        view.hud.autoresizingMask=NSViewWidthSizable|NSViewHeightSizable;
        [view addSubview:view.hud];
        [window makeFirstResponder:view];[window center];
        if(probe>0){
            [window orderBack:nil];
            dispatch_after(dispatch_time(DISPATCH_TIME_NOW,15*NSEC_PER_SEC),dispatch_get_main_queue(),^{
                if(!finished){fprintf(stderr,"Window probe timed out after %d draws\n",generationFrames);exit(4);}
            });
        }else{
            [window makeKeyAndOrderFront:nil];
            [NSApp activateIgnoringOtherApps:YES];
        }
        [NSApp run];
        return 0;
    }
}
