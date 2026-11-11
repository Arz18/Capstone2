// Minimal XR_FB_passthrough bridge. Unity compiles this Android source plug-in
// into libil2cpp, so it needs neither a second OpenXR loader nor the Meta SDK.
// ABI declarations follow the Khronos OpenXR registry (XR_FB_passthrough v3).
// https://registry.khronos.org/OpenXR/specs/1.0/man/html/XR_FB_passthrough.html
#include <cstdint>
#include <cstddef>
#include <cstring>
#include <mutex>

namespace capstone_pt
{
using Handle = uint64_t;
using Result = int32_t;
using VoidFunction = void (*)();
struct LayerHeader { int32_t type; const void* next; uint64_t flags; Handle space; };
struct ProjectionLayer { int32_t type; const void* next; uint64_t flags; Handle space; uint32_t viewCount; const void* views; };
struct FrameEndInfo { int32_t type; const void* next; int64_t displayTime; int32_t environmentBlendMode; uint32_t layerCount; const LayerHeader* const* layers; };
struct PassthroughCreateInfo { int32_t type; const void* next; uint64_t flags; };
struct PassthroughLayerCreateInfo { int32_t type; const void* next; Handle passthrough; uint64_t flags; int32_t purpose; };
struct PassthroughLayer { int32_t type; const void* next; uint64_t flags; Handle space; Handle layerHandle; };
static_assert(sizeof(void*) == 8, "Quest passthrough requires an Android 64-bit build.");
static_assert(sizeof(FrameEndInfo) == 40 && offsetof(FrameEndInfo, layers) == 32, "OpenXR frame ABI mismatch.");
static_assert(sizeof(ProjectionLayer) == 48 && offsetof(ProjectionLayer, views) == 40, "OpenXR projection ABI mismatch.");
static_assert(sizeof(PassthroughLayer) == 40 && sizeof(PassthroughLayerCreateInfo) == 40, "OpenXR passthrough ABI mismatch.");
using GetProcAddress = Result (*)(Handle, const char*, VoidFunction*);
using EndFrame = Result (*)(Handle, const FrameEndInfo*);
using CreatePassthrough = Result (*)(Handle, const PassthroughCreateInfo*, Handle*);
using CreateLayer = Result (*)(Handle, const PassthroughLayerCreateInfo*, Handle*);
using HandleCall = Result (*)(Handle);

static std::mutex gate;
static GetProcAddress nextGetProc = nullptr;
static EndFrame nextEndFrame = nullptr;
static CreatePassthrough createPassthrough = nullptr;
static CreateLayer createLayer = nullptr;
static HandleCall destroyPassthrough = nullptr, destroyLayer = nullptr;
static HandleCall pausePassthrough = nullptr, pauseLayer = nullptr;
static Handle instance = 0, session = 0, passthrough = 0, layer = 0;
static bool running = false;

static void StopLocked()
{
    running = false;
    // Serialize destruction with frame submission: no frame can reference a freed layer.
    if (layer != 0)
    {
        if (pauseLayer) pauseLayer(layer);
        if (destroyLayer) destroyLayer(layer);
        layer = 0;
    }
    if (passthrough != 0)
    {
        if (pausePassthrough) pausePassthrough(passthrough);
        if (destroyPassthrough) destroyPassthrough(passthrough);
        passthrough = 0;
    }
}

static Result SubmitFrame(Handle frameSession, const FrameEndInfo* source)
{
    std::lock_guard<std::mutex> lock(gate);
    if (!nextEndFrame) return -7; // XR_ERROR_FUNCTION_UNSUPPORTED
    // Never add a layer to a zero-layer frame (the runtime may have shouldRender=false).
    if (!running || !source || frameSession != session || source->layerCount == 0)
        return nextEndFrame(frameSession, source);

    // No heap allocation or managed callbacks on Unity's render thread.
    constexpr uint32_t MaxLayers = 64;
    if (source->layerCount >= MaxLayers) return nextEndFrame(frameSession, source);
    const LayerHeader* layers[MaxLayers];
    ProjectionLayer projections[MaxLayers];
    PassthroughLayer room = {1000118003, nullptr, 2, 0, layer};
    layers[0] = reinterpret_cast<const LayerHeader*>(&room);
    for (uint32_t i = 0; i < source->layerCount; ++i)
    {
        const LayerHeader* original = source->layers[i];
        if (original && original->type == 35) // XR_TYPE_COMPOSITION_LAYER_PROJECTION
        {
            projections[i] = *reinterpret_cast<const ProjectionLayer*>(original);
            // Respect texture alpha so clear pixels reveal the room underlay.
            projections[i].flags |= 2; // XR_COMPOSITION_LAYER_BLEND_TEXTURE_SOURCE_ALPHA_BIT
            layers[i + 1] = reinterpret_cast<const LayerHeader*>(&projections[i]);
        }
        else layers[i + 1] = original;
    }
    FrameEndInfo frame = *source;
    // Quest requires OPAQUE even when a passthrough underlay is submitted.
    frame.environmentBlendMode = 1;
    frame.layerCount = source->layerCount + 1;
    frame.layers = layers;
    return nextEndFrame(frameSession, &frame);
}

static Result GetProc(Handle xrInstance, const char* name, VoidFunction* function)
{
    if (!nextGetProc) return -7;
    Result result = nextGetProc(xrInstance, name, function);
    if (result >= 0 && function && name && std::strcmp(name, "xrEndFrame") == 0)
    {
        nextEndFrame = reinterpret_cast<EndFrame>(*function);
        *function = reinterpret_cast<VoidFunction>(&SubmitFrame);
    }
    return result;
}

template<typename T> static bool Load(const char* name, T& target)
{
    VoidFunction address = nullptr;
    if (!nextGetProc || nextGetProc(instance, name, &address) < 0 || !address) return false;
    target = reinterpret_cast<T>(address);
    return true;
}
}

#define CAPSTONE_EXPORT extern "C" __attribute__((visibility("default")))

CAPSTONE_EXPORT void* CapstonePT_Hook(void* original)
{
    using namespace capstone_pt;
    std::lock_guard<std::mutex> lock(gate);
    nextGetProc = reinterpret_cast<GetProcAddress>(original);
    return reinterpret_cast<void*>(&GetProc);
}

CAPSTONE_EXPORT int CapstonePT_Initialize(uint64_t xrInstance)
{
    using namespace capstone_pt;
    std::lock_guard<std::mutex> lock(gate);
    instance = xrInstance;
    return Load("xrCreatePassthroughFB", createPassthrough)
        && Load("xrDestroyPassthroughFB", destroyPassthrough)
        && Load("xrCreatePassthroughLayerFB", createLayer)
        && Load("xrDestroyPassthroughLayerFB", destroyLayer)
        && Load("xrPassthroughPauseFB", pausePassthrough)
        && Load("xrPassthroughLayerPauseFB", pauseLayer);
}

CAPSTONE_EXPORT void CapstonePT_SetSession(uint64_t xrSession)
{
    using namespace capstone_pt;
    std::lock_guard<std::mutex> lock(gate);
    StopLocked();
    session = xrSession;
}

CAPSTONE_EXPORT int CapstonePT_Begin()
{
    using namespace capstone_pt;
    std::lock_guard<std::mutex> lock(gate);
    if (running) return 0;
    if (!session || !createPassthrough || !createLayer || !nextEndFrame) return -28;
    PassthroughCreateInfo info = {1000118001, nullptr, 1}; // Running at creation.
    Result result = createPassthrough(session, &info, &passthrough);
    if (result < 0) { passthrough = 0; return result; }
    PassthroughLayerCreateInfo layerInfo = {1000118002, nullptr, passthrough, 1, 0}; // Reconstruction.
    result = createLayer(session, &layerInfo, &layer);
    if (result < 0) { layer = 0; StopLocked(); return result; }
    running = true;
    return result;
}

CAPSTONE_EXPORT void CapstonePT_End()
{
    using namespace capstone_pt;
    std::lock_guard<std::mutex> lock(gate);
    StopLocked();
}

CAPSTONE_EXPORT int CapstonePT_IsRunning()
{
    using namespace capstone_pt;
    std::lock_guard<std::mutex> lock(gate);
    return running ? 1 : 0;
}
