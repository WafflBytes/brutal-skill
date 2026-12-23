// Recipes 7.46-7.48: bugs and traps reported upstream (github.com/ahwootech/BRUTAL/issues) and confirmed on the
// packages the skill is verified against. Headless.
// 7.46 glTF: interleaved accessors (B16), missing arrays (T63), what SerializeModelJson writes (B17).
// 7.47 saving Numerics types with System.Text.Json (T60).
// 7.48 the rest: B15, B18, B19, B21, T62, T64. A failure there usually means upstream fixed it: update the entry.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Brutal;
using Brutal.GlfwApi;
using Brutal.GltfApi;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using Brutal.SlangApi;
using Brutal.VulkanApi;

static unsafe partial class Recipes
{
    // ---- 7.46 glTF, any vertex layout --------------------------------------------------------------------------

    // Reads an accessor whether its buffer view is interleaved or tightly packed (GetAccessorBufferSpan can't: B16).
    static T[] ReadAccessor<T>(GltfLoader loader, int index)
        where T : unmanaged
    {
        var acc = loader.GltfJson.Accessors[index];
        var viewIndex = acc.BufferView ?? throw new NotSupportedException("sparse accessor without a buffer view");
        var view = loader.GetBufferView(viewIndex)[acc.ByteOffset..];
        var stride = loader.GltfJson.BufferViews[viewIndex].ByteStride ?? Unsafe.SizeOf<T>();
        var result = new T[acc.Count];
        for (var i = 0; i < result.Length; i++)
            result[i] = MemoryMarshal.Read<T>(view[(i * stride)..]);
        return result;
    }

    public static void GltfInterleavedRecipe()
    {
        // Two vertices, position + normal in one 24-byte-stride view that ends right after the last normal: valid glTF,
        // and what several exporters write.
        float[] vertices = [1, 2, 3, 0, 0, 1, 4, 5, 6, 0, 1, 0];
        var base64 = Convert.ToBase64String(MemoryMarshal.AsBytes<float>(vertices));
        var path = Path.Combine(Path.GetTempPath(), $"recipecheck-{Environment.ProcessId}.gltf");
        File.WriteAllText(path, $$"""
            { "asset": { "version": "2.0" },
              "buffers": [ { "byteLength": 48, "uri": "data:application/octet-stream;base64,{{base64}}" } ],
              "bufferViews": [ { "buffer": 0, "byteLength": 48, "byteStride": 24 } ],
              "accessors": [
                { "bufferView": 0, "componentType": 5126, "count": 2, "type": "VEC3" },
                { "bufferView": 0, "byteOffset": 12, "componentType": 5126, "count": 2, "type": "VEC3" } ],
              "nodes": [ { "mesh": 0 } ],
              "meshes": [ { "primitives": [ { "attributes": { "POSITION": 0, "NORMAL": 1 } } ] } ] }
            """);
        try
        {
            using (var loader = new GltfLoader(path))
            {
                var positions = ReadAccessor<float3>(loader, 0);
                var normals = ReadAccessor<float3>(loader, 1);
                Check(positions[1].Equals(new float3(4, 5, 6)) && normals[1].Equals(new float3(0, 1, 0)), "ReadAccessor reads interleaved data");

                var threw = false;
                try { loader.GetAccessorBufferSpan(1); }
                catch (ArgumentOutOfRangeException) { threw = true; }
                Check(threw, "B16: GetAccessorBufferSpan throws on the interleaved normals; if this fails, upstream fixed it");

                var gltf = loader.GltfJson;
                Check(gltf.Animations is null && gltf.Materials is null && gltf.Skins is null && gltf.Images is null, "T63: arrays missing from the file are null, not empty");
                foreach (var animation in gltf.Animations ?? [])
                    Check(false, $"no animations expected, got {animation}");
                using (var saved = JsonDocument.Parse(gltf.SerializeModelJson()))
                {
                    var type = saved.RootElement.GetProperty("accessors"u8)[0].GetProperty("type"u8).GetString();
                    var node = saved.RootElement.GetProperty("nodes"u8)[0];
                    Check(type == "Vec3", $"B17: saving writes \"Vec3\", not glTF's \"VEC3\" (got {type}); if this fails, upstream fixed it");
                    Check(node.TryGetProperty("matrix"u8, out _) && node.TryGetProperty("translation"u8, out _), "B17: a saved node has both matrix and translation; if this fails, upstream fixed it");
                }

                loader.Scale(10);
                var scaled = ReadAccessor<float3>(loader, 0);
                var normal = ReadAccessor<float3>(loader, 1);
                Console.WriteLine($"     Scale(10) on interleaved data: positions {scaled[0]}, {scaled[1]}; normals {normal[0]}, {normal[1]}");
                Check(!normal[0].Equals(new float3(0, 0, 1)), "B16: Scale steps 12 bytes, so it scales the interleaved normals too; if this fails, upstream fixed it");

                gltf.Nodes = null!; // what a file without nodes gives
                threw = false;
                try { loader.Scale(1); }
                catch (NullReferenceException) { threw = true; }
                Check(threw, "T63: Scale throws on a file without nodes; if this fails, upstream fixed it");
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    // ---- 7.47 Numerics in a JSON save --------------------------------------------------------------------------

    sealed class Float3Json : JsonConverter<float3>
    {
        public override float3 Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
        {
            var a = JsonSerializer.Deserialize<float[]>(ref r, o);
            return a is { Length: 3 } ? new float3(a[0], a[1], a[2]) : throw new JsonException("expected [x, y, z]");
        }

        public override void Write(Utf8JsonWriter w, float3 v, JsonSerializerOptions o)
        {
            w.WriteStartArray();
            w.WriteNumberValue(v.X);
            w.WriteNumberValue(v.Y);
            w.WriteNumberValue(v.Z);
            w.WriteEndArray();
        }
    }

    sealed record SaveGame(float3 Position, int Health);

    public static void NumericsJsonRecipe()
    {
        var options = new JsonSerializerOptions { Converters = { new Float3Json() } };
        var save = new SaveGame(new float3(1.5f, -2, 3), 7);
        var json = JsonSerializer.SerializeToUtf8Bytes(save, options);
        Console.WriteLine($"     {Encoding.UTF8.GetString(json)}");
        Check(JsonSerializer.Deserialize<SaveGame>(json, options) == save, "a save with a float3 converter round-trips");

        var threw = false;
        try { JsonSerializer.SerializeToUtf8Bytes(save); }
        catch (JsonException) { threw = true; }
        Check(threw, "T60: float3 without a converter throws JsonException (object cycle); if this fails, upstream fixed it");
        Check(JsonSerializer.Deserialize<float3>("{\"X\":1,\"Y\":2,\"Z\":3}"u8).Equals(float3.Zero), "T60: reading a float3 without a converter silently gives zero");
        Check(!Encoding.UTF8.GetString(JsonSerializer.SerializeToUtf8Bytes(floatQuat.Identity)).Contains("\"W\""), "T60: a floatQuat is written without its values, no exception");

        // IncludeFields fixes the quaternion and reading, not writing vectors and matrices.
        var fields = new JsonSerializerOptions { IncludeFields = true };
        var turned = new floatQuat(0, 1, 0, 0);
        Check(JsonSerializer.Deserialize<floatQuat>(JsonSerializer.SerializeToUtf8Bytes(turned, fields), fields).Equals(turned), "IncludeFields round-trips a floatQuat");
        Check(JsonSerializer.Deserialize<float3>("{\"X\":1,\"Y\":2,\"Z\":3}"u8, fields).Equals(new float3(1, 2, 3)), "IncludeFields reads a float3");
        foreach (var value in new object[] { new float2(1, 2), new float3(1, 2, 3), new int2(1, 2), float4x4.Identity })
        {
            threw = false;
            try { JsonSerializer.SerializeToUtf8Bytes(value, fields); }
            catch (JsonException) { threw = true; }
            Check(threw, $"T60: writing a {value.GetType().Name} throws even with IncludeFields; if this fails, upstream fixed it");
        }
    }

    // ---- 7.48 other reported bugs that are still in the packages -----------------------------------------------

    public static void UpstreamBugsRecipe()
    {
        const string Fixed = "; if this fails, upstream fixed it";

        Check((ulong)(nuint)ByteSize.Of<Guid>(300_000_000) != 4_800_000_000, "B15: ByteSize.Of<T>(count) overflows above 2 GB" + Fixed);
        Check((ulong)(nuint)(ByteSize.Of<Guid>() * (ElementCount)300_000_000) == 4_800_000_000, "ByteSize.Of<T>() * count doesn't overflow");

        // B18: the texture's address comes back in _TexID instead of _TexData.
        var texture = (ImTextureData*)NativeMemory.AllocZeroed((nuint)sizeof(ImTextureData));
        var texRef = ((ImTextureDataPtr)texture).GetTexRef();
        Check(*(nint*)&texRef._TexData == 0 && *(nint*)&texRef._TexID == (nint)texture, "B18: GetTexRef returns its fields swapped" + Fixed);
        var byHand = new ImTextureRef { _TexData = texture };
        Check(*(nint*)&byHand._TexData == (nint)texture && *(nint*)&byHand._TexID == 0, "an ImTextureRef built by hand is right");
        NativeMemory.Free(texture);

        // B21: the 512th reuse of a font atlas slot gives a negative id, which RemoveCustomRect can't resolve.
        ImGui.CreateContext();
        try
        {
            var io = ImGui.GetIO();
            io.BackendFlags |= ImGuiBackendFlags.RendererHasTextures;
            var firstBad = -1;
            for (var i = 0; i < 1200; i++) // past the bad id: the packaged native must not abort either
            {
                var id = io.Fonts.AddCustomRect(8, 8);
                if (*(int*)&id < 0 && firstBad < 0)
                    firstBad = i;
                io.Fonts.RemoveCustomRect(id);
            }
            Console.WriteLine($"     first bad font atlas id after {firstBad} reuses");
            Check(firstBad == 512, "B21: the atlas id goes negative at the 512th reuse" + Fixed);
        }
        finally
        {
            ImGui.DestroyContext();
        }

        // B19: characters above U+FFFF lose their high bits. The Null platform needs no display.
        Glfw.SetInitHint(GlfwInitHint.Platform, (int)GlfwPlatform.Null);
        Check(Glfw.Init(), "GLFW init (Null platform)");
        try
        {
            Glfw.WindowHint(GlfwWindowHint.ClientApi, 0);
            var window = Glfw.CreateWindow(new GlfwWindow.CreateInfo { Title = "RecipeCheck", Size = new int2(64, 64) });
            uint got = 0;
            window.OnChar += (_, codepoint) => got = codepoint;
            var installed = Glfw.PInvoke.SetCharCallback(window, null!);
            Glfw.PInvoke.SetCharCallback(window, installed);
            installed((GlfwWindowHandle*)window.NativeHandle, 0x1F600);
            window.Dispose();
            Check(got == 0xF600, $"B19: OnChar truncates U+1F600 to U+F600 (got U+{got:X})" + Fixed);
        }
        finally
        {
            Glfw.Terminate();
            Glfw.SetInitHint(GlfwInitHint.Platform, 0x00060000); // GLFW_ANY_PLATFORM: init hints outlive Terminate
        }

        // T64: a handle struct as a dictionary key boxes on every lookup; its VkHandle doesn't.
        var view = new VkImageView(1);
        var byHandle = new Dictionary<VkImageView, int> { [view] = 1 };
        var byValue = new Dictionary<nint, int> { [view.VkHandle] = 1 };
        byHandle.TryGetValue(view, out _); // warm up both, so only the lookups are measured
        byValue.TryGetValue(view.VkHandle, out _);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++) byHandle.TryGetValue(view, out _);
        var boxed = GC.GetAllocatedBytesForCurrentThread() - before;
        before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++) byValue.TryGetValue(view.VkHandle, out _);
        var plain = GC.GetAllocatedBytesForCurrentThread() - before;
        Console.WriteLine($"     handle as dictionary key: {boxed / 1000} bytes per lookup, by VkHandle: {plain / 1000}");
        Check(boxed > 10_000, "T64: handle structs box when used as a key" + Fixed);
        Check(plain < 1000, $"keying by VkHandle doesn't allocate per lookup ({plain} bytes in 1000)");

        // T62: a Slang session reads matrices the way HLSL's row_major does, so a Numerics matrix (row-vector, uploaded
        // unchanged) goes on the right: mul(v, m). Slang's GLSL output shows it: "m * v" on column_major storage is
        // exactly what 7.29 writes by hand.
        Check(SlangPosition("mul(float4(p, 1), u.mvp)", default) == "column_major m*v", "T62: mul(v, m) by default equals 7.29's GLSL");
        Check(SlangPosition("mul(u.mvp, float4(p, 1))", default) == "column_major v*m", "T62: mul(m, v) by default needs a transposed matrix");
        Check(SlangPosition("mul(u.mvp, float4(p, 1))", MatrixLayoutMode.ColumnMajor) == "row_major v*m", "T62: ColumnMajor makes mul(m, v) match instead");
    }

    static string SlangPosition(string expression, MatrixLayoutMode mode)
    {
        var global = Slang.CreateGlobalSession();
        ProfileID profile;
        fixed (byte* p = "glsl_450"u8)
            profile = global.FindProfile(p);
        var target = new TargetDesc { StructureSize = ByteSize.Of<TargetDesc>(), Format = CompileTarget.Glsl, Profile = profile };
        var desc = new SessionDesc { StructureSize = ByteSize.Of<SessionDesc>(), Targets = &target, TargetCount = 1, DefaultMatrixLayoutMode = mode };
        global.CreateSession(ref desc, out var session).ThrowIfFailure();
        var source = $$"""
            struct U { float4x4 mvp; };
            ConstantBuffer<U> u;
            [shader("vertex")]
            float4 main(float3 p : POSITION) : SV_Position { return {{expression}}; }
            """;
        var module = session.LoadModuleFromSourceString("matrices", "matrices.slang", source, out var diag);
        Check(module != null, $"the matrix shader compiled ({DiagText(diag)})");
        IEntryPoint entry;
        fixed (byte* n = "main"u8)
            module!.FindEntryPointByName(n, out entry).ThrowIfFailure();
        var program = session.CreateCompositeComponentType([module, entry], out var composeDiag);
        program.Link(out var linked, out var linkDiag).ThrowIfFailure();
        linked.GetEntryPointCode(0, 0, out var code, out var codeDiag).ThrowIfFailure();
        var glsl = Encoding.UTF8.GetString(code.AsSpan());
        foreach (var o in new object?[] { code, codeDiag, linkDiag, linked, composeDiag, program, entry, diag, module, session, global })
            Slang.Release(o);
        var position = glsl.Split('\n').First(l => l.Contains("gl_Position ="));
        var layout = glsl.Contains("layout(row_major) uniform") ? "row_major" : "column_major";
        return $"{layout} {(position.IndexOf("mvp", StringComparison.Ordinal) < position.IndexOf("vec4", StringComparison.Ordinal) ? "m*v" : "v*m")}";
    }
}
