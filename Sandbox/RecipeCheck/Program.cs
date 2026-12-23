// RecipeCheck: executes the brutal skill's recipes and checks their results.
// Usage: dotnet run -c Release --project Sandbox/RecipeCheck [-- <recipe filter...>] [--no-window] [--no-vulkan]
// Exit code = number of failed recipes (0 = all pass).
using System.Diagnostics;
using Brutal;
using Brutal.Box2DApi;
using Brutal.Collections;
using Brutal.Concurrency.Jobs;
using Brutal.GlfwApi;
using Brutal.JoltApi;
using Brutal.Logging;
using Brutal.Numerics;
using Brutal.ShaderCApi;
using Brutal.StbApi;
using Brutal.VulkanApi;
using Microsoft.Extensions.Logging;

// Child process for recipe 7.39 (a Monitor crash has to happen in a process of its own).
if (args is ["--monitor-child", var childMode, var childRoot])
    return Recipes.MonitorChild(childMode, childRoot);
// Child process for recipe 7.43 (NotCurses takes over the terminal).
if (args is ["--notcurses-child", var ncResult])
    return Recipes.NotCursesChild(ncResult);

var noWindow = args.Contains("--no-window");
var noVulkan = args.Contains("--no-vulkan");
var filters = args.Where(a => !a.StartsWith("--")).ToArray();

var recipes = new (string Id, string Name, Action Run)[]
{
    ("7.1", "Logging", Recipes.Logging),
    ("7.2", "Numerics", Recipes.Numerics),
    ("7.3", "NativeList", Recipes.NativeListRecipe),
    ("7.4", "Jobs", Recipes.Jobs),
    ("7.5", "Box2D", Recipes.Box2DRecipe),
    ("7.6", "Jolt", Recipes.JoltRecipe),
    ("7.44", "Jolt mesh, convex hull, height field (T36 fixed in 2026.10.4)", Recipes.JoltMeshHull),
    ("7.7", "ShaderC", Recipes.ShaderCRecipe),
    ("7.8", "GLFW", noWindow ? Recipes.GlfwNullPlatform : Recipes.GlfwWindow),
    ("7.10", "Stb round trip + T1", Recipes.StbRoundTrip),
    ("7.11", "Vulkan instance", noVulkan ? () => throw new SkipException("--no-vulkan") : Recipes.VulkanInstance),
    ("7.18", "SDL_image", Recipes.SdlImageRecipe),
    ("7.19", "SDL_ttf", Recipes.SdlTtfRecipe),
    ("7.20", "SDL_mixer", Recipes.SdlMixerRecipe),
    ("7.21", "ImGui on GLFW + OpenGL", noWindow ? () => throw new SkipException("--no-window") : Recipes.ImGuiRecipe),
    ("7.22", "Box2D contact/hit/sensor events + T42", Recipes.Box2DEventsRecipe),
    ("7.23", "RakNet loopback client/server", Recipes.RakNetRecipe),
    ("7.24", "SDL3 gamepad (virtual device)", Recipes.GamepadRecipe),
    ("7.45", "SDL3 text input, synthetic text events, clipboard", noWindow ? () => throw new SkipException("--no-window") : Recipes.TextInputRecipe),
    ("7.25", "glTF loaded and drawn with OpenGL", noWindow ? () => throw new SkipException("--no-window") : Recipes.GltfRecipe),
    ("7.26", "Numerics quaternion conventions", Recipes.QuaternionRecipe),
    ("7.27", "Jolt body tuning + determinism", Recipes.JoltTuningRecipe),
    ("7.28", "RakNet failure paths (full, failed, leave, crash)", Recipes.RakNetFailuresRecipe),
    ("7.32", "OpenAL device, buffer, source state machine", Recipes.OpenAlRecipe),
    ("T30", "OpenAL Soft beside the exe + its LGPL v2 licences copied", Recipes.OpenAlLicenceTrap),
    ("7.34", "Jolt constraints, compounds, characters", Recipes.JoltAdvancedRecipe),
    ("7.35", "ImGui on SDL + OpenGL (hand-written glue)", noWindow ? () => throw new SkipException("--no-window") : Recipes.ImGuiSdlRecipe),
    ("7.36", "ImGui on SDL_RenderGeometry (software renderer)", Recipes.ImGuiSdlRenderRecipe),
    ("7.37", "Localization: LString, ResX provider, B6", Recipes.LocalizationRecipe),
    ("7.38", "Texture: Basis KTX2 (T32), DDS, LoadFromMemory", Recipes.TextureRecipe),
    ("7.39", "Monitor: log file, crash dump, crash tail (T29)", Recipes.MonitorRecipe),
    ("7.40", "Slang: compute shader to SPIR-V, diagnostics", Recipes.SlangRecipe),
    ("7.41", "NativeFileDialog: open, save, folder (Win32-driven)", noWindow ? () => throw new SkipException("--no-window") : Recipes.NativeFileDialogRecipe),
    ("7.42", "RenderDoc not installed: opt-in, load failure, latch", Recipes.RenderDocRecipe),
    ("7.43", "NotCurses in a terminal (GNU screen, Linux)", Recipes.NotCursesRecipe),
    ("7.46", "glTF: interleaved accessors, missing arrays, saving (B16, B17, T63)", Recipes.GltfInterleavedRecipe),
    ("7.47", "Numerics in a JSON save (T60)", Recipes.NumericsJsonRecipe),
    ("7.48", "Reported upstream, still present (B15, B18, B19, B21, T62, T64)", Recipes.UpstreamBugsRecipe),
};

var failed = 0;
foreach (var (id, name, run) in recipes)
{
    if (filters.Length > 0 && !filters.Any(f => id == f || name.Contains(f, StringComparison.OrdinalIgnoreCase)))
        continue;
    var sw = Stopwatch.StartNew();
    try
    {
        run();
        Console.WriteLine($"PASS {id,-5} {name} ({sw.ElapsedMilliseconds} ms)");
    }
    catch (SkipException e)
    {
        Console.WriteLine($"SKIP {id,-5} {name}: {e.Message}");
    }
    catch (Exception e)
    {
        failed++;
        Console.WriteLine($"FAIL {id,-5} {name}: {e.GetType().Name}: {e.Message}");
        if (Environment.GetEnvironmentVariable("RECIPECHECK_STACK") == "1") Console.WriteLine(e.StackTrace);
    }
}
Console.WriteLine(failed == 0 ? "All recipes passed." : $"{failed} recipe(s) failed.");
return failed;

sealed class SkipException(string message) : Exception(message);

sealed class FillJob(int[] d, int s, int e) : IJob
{
    public void Run()
    {
        for (var i = s; i < e; i++)
            d[i] = 1;
    }
}

static unsafe partial class Recipes
{
    internal static void Check(bool condition, string what)
    {
        if (!condition)
            throw new InvalidOperationException($"check failed: {what}");
    }

    public static void Logging()
    {
        LogSystem.Initialize(b => b.AddSimpleConsole(o => o.SingleLine = true).SetMinimumLevel(LogLevel.Information));
        var log = LogCategory.Make("RecipeCheck");
        log.Info($"Started on {Environment.ProcessorCount} cores");
    }

    public static void Numerics()
    {
        var p = new double3(1e9, 0, 0) + new double3(0.001, 0, 0);
        Check(p.X == 1e9 + 0.001, "double3 keeps precision");
        var v = new float3(3, 4, 0);
        Check(v.Length() == 5, "float3.Length() == 5");
        var yx = v.YX;
        Check(yx.X == 4 && yx.Y == 3, "swizzle YX");
        Check(float3.NormalizeOrZero(float3.Zero).Equals(float3.Zero), "NormalizeOrZero(zero)");
        var moved = float3.Transform(float3.Zero, float4x4.CreateTranslation(new float3(1, 2, 3)));
        Check(moved.Equals(new float3(1, 2, 3)), "Transform by translation");
        var threw = false;
        try
        {
            _ = float3.Normalize(float3.Zero);
        }
        catch (Exception)
        {
            threw = true;
        }
        Check(threw, "Normalize(zero) throws (T19)");
    }

    public static void NativeListRecipe()
    {
        using var list = new NativeList<float2>();
        for (var i = 0; i < 10; i++)
            list.Add(new float2(i, 2 * i));
        var sum = 0f;
        foreach (var item in list.AsSpan())
            sum += item.Y;
        Check(list.Count.Value == 10, "Count.Value == 10");
        Check(sum == 90, "sum over AsSpan()");
    }

    public static void Jobs()
    {
        var data = new int[100_000];
        var scheduler = new JobScheduler(4, "Workers");
        for (var s = 0; s < data.Length; s += 10_000)
            scheduler.Queue(new FillJob(data, s, Math.Min(s + 10_000, data.Length)), timeCostEstimate: 1);
        scheduler.ExecuteJobs();
        scheduler.Wait();
        Check(data.Sum() == data.Length, "every element filled");
    }

    public static void Box2DRecipe()
    {
        var world = Box2D.CreateWorld(B2WorldDef.Default with { Gravity = new float2(0, -10) });
        var ground = world.CreateBody(B2BodyDef.Default with { Position = new float2(0, -1) });
        ground.CreatePolygonShape(B2ShapeDef.Default, Box2D.MakeBox(50, 1));
        var body = world.CreateBody(B2BodyDef.Default with { Type = B2BodyType.Dynamic, Position = new float2(0, 10) });
        body.CreatePolygonShape(B2ShapeDef.Default, Box2D.MakeBox(0.5f, 0.5f));
        for (var i = 0; i < 240; i++)
            world.Step(1 / 60f, 4);
        float2 pos = body.GetPosition();
        world.Dispose();
        Check(Math.Abs(pos.Y - 0.5f) < 0.05f, $"box rests on the ground (y={pos.Y})");
    }

    public static void JoltRecipe()
    {
        Jolt.RegisterDefaultAllocator();
        Factory.Instance = Factory.Create();
        Jolt.RegisterTypes();
        const ushort Static = 0, Moving = 1;
        var bp = BroadPhaseLayerInterfaceTable.Create(2, 2);
        bp.MapObjectToBroadPhaseLayer(Static, 0);
        bp.MapObjectToBroadPhaseLayer(Moving, 1);
        var pairs = ObjectLayerPairFilterTable.Create(2);
        pairs.EnableCollision(Moving, Static);
        pairs.EnableCollision(Moving, Moving);
        var objVsBp = ObjectVsBroadPhaseLayerFilterTable.Create(bp, 2, pairs, 2);
        var temp = TempAllocatorImpl.Create(10 * 1024 * 1024);
        var jobs = JobSystemThreadPool.Create(2048, 8, Environment.ProcessorCount - 1);
        var physics = PhysicsSystem.Create();
        physics.Init(1024, 0, 1024, 1024, bp, objVsBp, pairs);
        physics.SetGravity(new float3(0, -9.81f, 0));
        var bodies = physics.GetBodyInterface();

        uint floor;
        using (var fs = BoxShapeSettings.Create(new float3(50, 1, 50), 0.05f, default))
        using (var shape = fs.CreateShape())
        using (var bcs = BodyCreationSettings.Create(shape, new float3(0, -1, 0), floatQuat.Identity, MotionType.Static, Static))
            floor = bodies.CreateAndAddBody(bcs, Activation.DontActivate);

        uint ball;
        using (var ss = SphereShapeSettings.Create(0.5f))
        using (var shape = ss.CreateShape())
        using (var bcs = BodyCreationSettings.Create(shape, new float3(0, 5, 0), floatQuat.Identity, MotionType.Dynamic, Moving))
            ball = bodies.CreateAndAddBody(bcs, Activation.Activate);

        physics.OptimizeBroadPhase();
        for (var i = 0; i < 120; i++)
            if (physics.Update(1 / 60f, 1, temp, jobs) != PhysicsUpdateError.None)
                throw new Exception("Jolt update error");
        float3 p = bodies.GetPosition(ball);

        bodies.RemoveBody(ball);
        bodies.DestroyBody(ball);
        bodies.RemoveBody(floor);
        bodies.DestroyBody(floor);
        physics.Dispose();
        jobs.Dispose();
        temp.Dispose();
        objVsBp.Dispose();
        pairs.Dispose();
        bp.Dispose();
        Jolt.UnregisterTypes();
        Factory.DestroyInstance();
        Check(Math.Abs(p.Y - 0.5f) < 0.1f, $"ball rests on the floor (y={p.Y})");
    }

    // Recipe 7.44 (skill references/jolt.md): mesh, convex-hull and height-field shapes. In Jolt 2026.10.2 their data never
    // reached Jolt (T36, ahwootech/BRUTAL issue #13); 2026.10.4 fixed it. Each shape gets a ball dropped on it, plus the
    // static-compound route, which still works and suits levels built from boxes.
    public static void JoltMeshHull()
    {
        Jolt.RegisterDefaultAllocator();
        Factory.Instance = Factory.Create();
        Jolt.RegisterTypes();
        try
        {
            var meshY = DropBallOnto(MeshFromQuad);
            Console.WriteLine($"     MeshShapeSettings.Create(triangles): ball rests at y={meshY:F2}");
            Check(Math.Abs(meshY - 0.5f) < 0.1f, $"a ball rests on a 2-triangle mesh floor (y={meshY})");

            float hullY;
            using (var hull = HullFromCube())
                hullY = hull.GetLocalBounds().Max.Y;
            Console.WriteLine($"     ConvexHullShapeSettings.Create(points): local bounds max y {hullY:F2}");
            Check(hullY > 0.9f && hullY < 1.1f, $"a convex hull from a cube's 8 corners has its top at y=1 (got {hullY})");

            var heightY = DropBallOnto(FlatHeightField);
            Console.WriteLine($"     HeightFieldShapeSettings.Create(samples, ...): ball rests at y={heightY:F2}");
            Check(Math.Abs(heightY - 0.5f) < 0.1f, $"a ball rests on a flat 64x64 height field (y={heightY})");

            var compoundY = DropBallOnto(() =>
            {
                using var compound = StaticCompoundShapeSettings.Create();
                using var box = BoxShapeSettings.Create(new float3(2.5f, 0.5f, 5), 0.05f, default);
                compound.AddShape(new float3(-2.5f, -0.5f, 0), floatQuat.Identity, box);
                compound.AddShape(new float3(2.5f, -0.5f, 0), floatQuat.Identity, box);
                return compound.CreateShape();
            });
            Console.WriteLine($"     StaticCompoundShapeSettings (2 boxes): ball rests at y={compoundY:F2} (0.50 = collides)");
            Check(Math.Abs(compoundY - 0.5f) < 0.1f, $"ball rests on the static compound (y={compoundY})");
        }
        finally
        {
            Jolt.UnregisterTypes();
            Factory.DestroyInstance();
        }
    }

    static Shape MeshFromQuad()
    {
        ReadOnlySpan<Triangle> quad =
        [
            Triangle.Create(new float3(-5, 0, -5), new float3(-5, 0, 5), new float3(5, 0, 5)),
            Triangle.Create(new float3(-5, 0, -5), new float3(5, 0, 5), new float3(5, 0, -5)),
        ];
        using var settings = MeshShapeSettings.Create(quad, ReadOnlySpan<PhysicsMaterial>.Empty);
        return settings.CreateShape();
    }

    static Shape HullFromCube()
    {
        ReadOnlySpan<float3> cube =
        [
            new(-1, -1, -1), new(1, -1, -1), new(-1, 1, -1), new(1, 1, -1),
            new(-1, -1, 1), new(1, -1, 1), new(-1, 1, 1), new(1, 1, 1),
        ];
        using var settings = ConvexHullShapeSettings.Create(cube);
        return settings.CreateShape();
    }

    static Shape FlatHeightField()
    {
        const int n = 64;
        var samples = (float*)System.Runtime.InteropServices.NativeMemory.AllocZeroed(n * n, sizeof(float));
        try
        {
            using var settings = HeightFieldShapeSettings.Create(
                samples, new float3(-31.5f, 0, -31.5f), new float3(1, 1, 1), n, default, ReadOnlySpan<PhysicsMaterial>.Empty);
            return settings.CreateShape();
        }
        finally
        {
            System.Runtime.InteropServices.NativeMemory.Free(samples);
        }
    }

    static float DropBallOnto(Func<Shape> createShape)
    {
        using var groundShape = createShape();
        const ushort Static = 0, Moving = 1;
        var bp = BroadPhaseLayerInterfaceTable.Create(2, 2);
        bp.MapObjectToBroadPhaseLayer(Static, 0);
        bp.MapObjectToBroadPhaseLayer(Moving, 1);
        var pairs = ObjectLayerPairFilterTable.Create(2);
        pairs.EnableCollision(Moving, Static);
        var objVsBp = ObjectVsBroadPhaseLayerFilterTable.Create(bp, 2, pairs, 2);
        var temp = TempAllocatorImpl.Create(10 * 1024 * 1024);
        var jobs = JobSystemThreadPool.Create(2048, 8, Environment.ProcessorCount - 1);
        var physics = PhysicsSystem.Create();
        physics.Init(1024, 0, 1024, 1024, bp, objVsBp, pairs);
        physics.SetGravity(new float3(0, -9.81f, 0));
        var bodies = physics.GetBodyInterface();
        uint ground;
        using (var bcs = BodyCreationSettings.Create(groundShape, float3.Zero, floatQuat.Identity, MotionType.Static, Static))
            ground = bodies.CreateAndAddBody(bcs, Activation.DontActivate);
        uint ball;
        using (var ss = SphereShapeSettings.Create(0.5f))
        using (var shape = ss.CreateShape())
        using (var bcs = BodyCreationSettings.Create(shape, new float3(0, 5, 0), floatQuat.Identity, MotionType.Dynamic, Moving))
            ball = bodies.CreateAndAddBody(bcs, Activation.Activate);
        physics.OptimizeBroadPhase();
        for (var i = 0; i < 120; i++)
            physics.Update(1 / 60f, 1, temp, jobs);
        var y = bodies.GetPosition(ball).Y;
        bodies.RemoveBody(ball);
        bodies.DestroyBody(ball);
        bodies.RemoveBody(ground);
        bodies.DestroyBody(ground);
        physics.Dispose();
        jobs.Dispose();
        temp.Dispose();
        objVsBp.Dispose();
        pairs.Dispose();
        bp.Dispose();
        return y;
    }

    public static void ShaderCRecipe()
    {
        using var compiler = ShaderC.CreateCompiler();
        using var options = ShaderC.CreateCompilerOptions();
        options.SetTargetEnv(TargetEnv.Vulkan, (uint)EnvVersion.Vulkan_1_3);
        options.SetOptimizationLevel(OptimizationLevel.Performance);
        var glsl = """
            #version 450
            layout(location = 0) in vec2 inPos;
            void main() { gl_Position = vec4(inPos, 0.0, 1.0); }
            """u8;
        using var result = compiler.Compile(glsl, ShaderKind.VertexShader, "tri.vert"u8, "main"u8, options);
        var spirv = new ReadOnlySpan<byte>(result.GetBytes(), (int)result.GetLength().Bytes).ToArray();
        Check(spirv.Length > 20 && BitConverter.ToUInt32(spirv, 0) == 0x07230203, "SPIR-V magic");
    }

    public static void GlfwWindow()
    {
        if (!Glfw.Init())
            throw new Exception("GLFW init failed");
        try
        {
            Glfw.WindowHint(GlfwWindowHint.ClientApi, 0);
            Glfw.WindowHint(GlfwWindowHint.Visible, 0);
            var window = Glfw.CreateWindow(new GlfwWindow.CreateInfo { Title = "RecipeCheck", Size = new int2(320, 200) });
            for (var i = 0; i < 5 && !window.ShouldClose; i++)
                Glfw.PollEvents();
            window.Dispose();
            var version = Glfw.PInvoke.GetVersionString();
            Console.WriteLine($"     GLFW {version}; Vulkan supported: {Glfw.VulkanSupported()}");
        }
        finally
        {
            Glfw.Terminate();
        }
    }

    public static void GlfwNullPlatform()
    {
        Glfw.SetInitHint(GlfwInitHint.Platform, (int)GlfwPlatform.Null);
        if (!Glfw.Init())
            throw new Exception("GLFW init (Null platform) failed");
        try
        {
            Glfw.WindowHint(GlfwWindowHint.ClientApi, 0);
            var window = Glfw.CreateWindow(new GlfwWindow.CreateInfo { Title = "RecipeCheck", Size = new int2(320, 200) });
            Glfw.PollEvents();
            window.Dispose();
        }
        finally
        {
            Glfw.Terminate();
        }
    }

    public static void StbRoundTrip()
    {
        var missing = Stb.Load(Path.Combine(AppContext.BaseDirectory, "does-not-exist.png"), 4);
        Check(missing.Data == null, "T1: missing file returns Data == null without throwing");
        missing.Dispose();

        const int w = 4, h = 2;
        var rgba = new byte[w * h * 4];
        for (var i = 0; i < rgba.Length; i++)
            rgba[i] = (byte)(i * 7);
        var path = Path.Combine(Path.GetTempPath(), $"recipecheck-{Environment.ProcessId}.png");
        try
        {
            Stb.WritePng(path, w, h, 4, rgba, w * 4);
            var png = File.ReadAllBytes(path);
            var image = Stb.LoadFromMemory(png, 4);
            try
            {
                Check(image.Data != null, "decode succeeded");
                Check(image.Width == w && image.Height == h, "dimensions survive");
                Check(image.AsSpan().SequenceEqual(rgba), "pixels survive");
            }
            finally
            {
                image.Dispose();
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    public static void VulkanInstance()
    {
        using var instance = Vulkan.CreateInstance(
            new Instance.CreateInfo
            {
                AppInfo = new VkApplicationInfo { ApiVersion = VK.API_VERSION_1_3 },
                EnabledExtensions = [],
                EnabledLayers = [],
            }
        );
        var count = 0;
        foreach (var pd in instance.PhysicalDevices)
        {
            var props = pd.GetProperties();
            var name = System.Text.Encoding.UTF8.GetString(props.DeviceName, 256).TrimEnd('\0');
            Console.WriteLine($"     GPU: {name} ({props.DeviceType})");
            count++;
            // T61: Vulkan's uint32_t fields are int here, so "no limit" (0xFFFFFFFF) reads as -1.
            var limits = props.Limits;
            Console.WriteLine($"     maxStorageBufferRange {limits.MaxStorageBufferRange} = {(uint)limits.MaxStorageBufferRange} as uint");
            Check((uint)limits.MaxStorageBufferRange >= 1 << 27, "T61: cast to uint, the limit is at least Vulkan's required 2^27");
        }
        Check(count > 0, "at least one physical device");
    }
}
