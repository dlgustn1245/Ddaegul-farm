using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// 화면의 3D 모델을 코드로 만든다. 메시와 재질을 직접 고치면 다음에 다시 만들 때 사라지므로 이 파일을 고친다.
//   Tools > 감자밭 > 작물 모델 다시 만들기: 폰 페이지의 외곽선으로 작물 메시와 재질을 만든다
//   Tools > 감자밭 > 배경 다시 만들기: 열려 있는 씬의 World를 지우고 새로 만든다
public static class FarmModels
{
    const string Models = "Assets/03_Resources/Models";
    const string Materials = "Assets/05_Materials/Farm";

    // ---------- 작물
    [MenuItem("Tools/감자밭/작물 모델 다시 만들기")]
    public static void BuildCrops()
    {
        Prepare();
        string html = File.ReadAllText("server/public/index.html"); // 모양의 원본은 폰 페이지 하나다
        CropModel("Potato", Path(html, "potato"), null, new Rect(35, 26, 145, 120), false, 0.86f, "Sample_Potato_A", new Color(1f, 0.87f, 0.72f));
        CropModel("SweetPotato", Path(html, "sweetpotato"), null, new Rect(5, 14, 232, 98), true, 0.95f, "Sample_SweetPotato", new Color(0.98f, 0.76f, 0.86f));
        CropModel("Carrot", Path(html, "carrot"), Path(html, "carrot-leaf"), new Rect(0, 8, 120, 170), false, 0.98f, "Sample_Carrot", new Color(1f, 0.74f, 0.55f));
        AssetDatabase.SaveAssets();
    }

    // view는 폰 페이지의 VIEW와 같아야 그림이 제자리에 입혀진다.
    static void CropModel(string name, List<Vector2> outline, List<Vector2> leaf, Rect view, bool sideways, float depth, string sample, Color tint)
    {
        Save(Inflate(outline, view, sideways, depth, 48, 56, out Vector2 center), name);
        Save(Inflate(outline, view, sideways, depth, 8, 10, out _), name + "_Collider"); // 볼록 충돌체는 삼각형 255개까지
        CropMaterial(name, sample, tint);
        if (leaf != null)
        {
            Save(Fan(leaf, new Vector2(60f, 62f), view, center), name + "_Leaf");
            CropMaterial(name + "_Leaf", sample, Color.white);
        }
    }

    // 그림 자리에는 예시 그림을 넣어 둔다. 실행 중에 Crop이 서버에서 받은 그림으로 바꾼다.
    static void CropMaterial(string name, string sample, Color tint)
    {
        var material = Material(name, tint, 0.38f, 0.35f, 3f);
        var drawing = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/03_Resources/Crops/Sample/{sample}.png");
        material.SetTexture("_BaseMap", drawing);
        material.SetTexture("_EmissionMap", drawing);
        Glowing(material);
    }

    // 실행 중에 밝기를 올릴 수 있게 발광을 켜 둔다. 켜 두지 않으면 빌드에서 빠진다.
    static void Glowing(Material material)
    {
        material.EnableKeyword("_EMISSION");
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
        material.SetColor("_EmissionColor", Color.white * 0.01f); // 완전히 검으면 유니티가 발광을 다시 꺼 버린다
    }

    // 외곽선을 한 줄씩 잘라 그 폭만큼 둥근 단면을 준다. 앞에서 보면 폰에서 그린 모양 그대로다.
    // 그림은 앞뒤에서 똑같이 비추고, 옆면으로 조금 감기게 해서 가장자리 선이 덜 늘어난다.
    static Mesh Inflate(List<Vector2> outline, Rect view, bool sideways, float depth, int rows, int around, out Vector2 center)
    {
        float min = float.MaxValue, max = float.MinValue;
        foreach (var p in outline)
        {
            float v = sideways ? p.x : p.y;
            min = Mathf.Min(min, v);
            max = Mathf.Max(max, v);
        }
        var bounds = new Bounds(outline[0], Vector3.zero);
        foreach (var p in outline)
        {
            bounds.Encapsulate(p);
        }
        center = bounds.center;

        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        for (int r = 0; r <= rows; r++)
        {
            float along = Mathf.Lerp(min, max, (1f - Mathf.Cos(Mathf.PI * r / rows)) / 2f);
            Slice(outline, along, sideways, out float middle, out float half);
            for (int a = 0; a < around; a++)
            {
                float angle = 2f * Mathf.PI * a / around;
                float side = Mathf.Cos(angle);
                float wrapped = 1f - Mathf.Acos(side) * 2f / Mathf.PI;
                float across = middle + half * side;
                float paint = middle + half * Mathf.Lerp(side, wrapped, 0.35f);
                var point = sideways ? new Vector2(along, across) : new Vector2(across, along);
                var painted = sideways ? new Vector2(along, paint) : new Vector2(paint, along);
                painted = center + (painted - center) * 0.93f; // 그림의 검은 테두리 안쪽만 입힌다
                var position = new Vector3(point.x - center.x, center.y - point.y, half * depth * Mathf.Sin(angle)) * 0.01f;
                position *= 1f + (Mathf.PerlinNoise(position.x * 2.3f + 9f, position.y * 2.3f + position.z * 1.7f + 5f) - 0.5f) * 0.05f; // 손으로 빚은 듯한 울퉁불퉁함
                vertices.Add(position);
                uvs.Add(Uv(painted, view));
            }
        }
        var triangles = new List<int>();
        for (int r = 0; r < rows; r++)
        {
            for (int a = 0; a < around; a++)
            {
                int p = r * around + a, q = r * around + (a + 1) % around;
                if (sideways)
                {
                    Quad(triangles, p, p + around, q, q + around);
                }
                else
                {
                    Quad(triangles, p, q, p + around, q + around);
                }
            }
        }
        return Finish(vertices, uvs, triangles);
    }

    static void Slice(List<Vector2> outline, float at, bool sideways, out float middle, out float half)
    {
        float low = float.MaxValue, high = float.MinValue;
        for (int i = 0; i < outline.Count; i++)
        {
            Vector2 a = outline[i], b = outline[(i + 1) % outline.Count];
            float a0 = sideways ? a.x : a.y, b0 = sideways ? b.x : b.y;
            if ((at < a0 && at < b0) || (at > a0 && at > b0))
            {
                continue;
            }
            float t = Mathf.Approximately(a0, b0) ? 0f : (at - a0) / (b0 - a0);
            float cross = sideways ? Mathf.Lerp(a.y, b.y, t) : Mathf.Lerp(a.x, b.x, t);
            low = Mathf.Min(low, cross);
            high = Mathf.Max(high, cross);
        }
        middle = (low + high) / 2f;
        half = Mathf.Max((high - low) / 2f, 0.01f);
    }

    // 잎: 한 점에서 외곽선까지 부채꼴로 펴고 가운데를 도톰하게 한다.
    static Mesh Fan(List<Vector2> outline, Vector2 from, Rect view, Vector2 center)
    {
        const int Steps = 14;
        const float Thick = 9f;
        float near = float.MaxValue, far = 0f;
        foreach (var p in outline)
        {
            near = Mathf.Min(near, Vector2.Distance(p, from));
            far = Mathf.Max(far, Vector2.Distance(p, from));
        }
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        for (int side = -1; side <= 1; side += 2)
        {
            int start = vertices.Count;
            foreach (var p in outline)
            {
                float lobe = Mathf.SmoothStep(0.25f, 1f, Mathf.InverseLerp(near, far, Vector2.Distance(p, from)));
                for (int s = 0; s <= Steps; s++)
                {
                    float t = (float)s / Steps;
                    var point = Vector2.Lerp(from, p, t);
                    float z = side * Thick * lobe * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(2f * t - 1f, 2f)));
                    if (s == 0)
                    {
                        z = side * 2f;
                    }
                    vertices.Add(new Vector3(point.x - center.x, center.y - point.y, z) * 0.01f);
                    uvs.Add(Uv(Vector2.Lerp(from, p, Mathf.Clamp(t * 0.84f, 0.45f, 1f)), view));
                }
            }
            int row = Steps + 1;
            for (int i = 0; i + 1 < outline.Count; i++)
            {
                for (int s = 0; s < Steps; s++)
                {
                    int p = start + i * row + s;
                    if (side < 0)
                    {
                        Quad(triangles, p, p + 1, p + row, p + row + 1);
                    }
                    else
                    {
                        Quad(triangles, p, p + row, p + 1, p + row + 1);
                    }
                }
            }
        }
        return Finish(vertices, uvs, triangles);
    }

    static Vector2 Uv(Vector2 p, Rect view)
    {
        return new Vector2((p.x - view.x) / view.width, 1f - (p.y - view.y) / view.height);
    }

    // 폰 페이지의 <path>를 점 목록으로 바꾼다. M과 C만 쓰는 곡선이다.
    static List<Vector2> Path(string html, string id)
    {
        string d = Regex.Match(html, $"<path id=\"{id}\"[^>]*? d=\"([^\"]+)\"").Groups[1].Value;
        var numbers = new List<float>();
        foreach (Match m in Regex.Matches(d, @"-?\d+(\.\d+)?"))
        {
            numbers.Add(float.Parse(m.Value, CultureInfo.InvariantCulture));
        }
        Vector2 At(int i) => new(numbers[i * 2], numbers[i * 2 + 1]);
        var points = new List<Vector2>();
        for (int i = 0; i + 3 < numbers.Count / 2; i += 3)
        {
            for (int k = 0; k < 20; k++)
            {
                float t = k / 20f, u = 1f - t;
                points.Add(u * u * u * At(i) + 3f * u * u * t * At(i + 1) + 3f * u * t * t * At(i + 2) + t * t * t * At(i + 3));
            }
        }
        points.Add(At(numbers.Count / 2 - 1));
        return points;
    }

    // ---------- 배경
    [MenuItem("Tools/감자밭/배경 다시 만들기")]
    public static void BuildWorld()
    {
        Random.InitState(7); // 고정값이라 다시 만들어도 같은 장면이 나온다
        Prepare();
        var old = GameObject.Find("World");
        if (old != null)
        {
            Object.DestroyImmediate(old);
        }
        new GameObject("World");
        Ground();
        Scenery();
        EffectModels();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
    }

    static float Height(float x, float z)
    {
        float wave = Mathf.Sin((z + Mathf.Sin(x * 0.35f) * 0.12f) * 2f * Mathf.PI / 1.7f);
        float lump = Mathf.PerlinNoise(x * 0.9f + 40f, z * 0.9f + 40f) - 0.5f;
        float ridge = Mathf.Sign(wave) * Mathf.Pow(Mathf.Abs(wave), 0.7f);
        return ridge * 0.09f + lump * 0.12f;
    }

    static void Ground()
    {
        const int Columns = 180, Rows = 110;
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        for (int r = 0; r <= Rows; r++)
        {
            for (int c = 0; c <= Columns; c++)
            {
                float x = Mathf.Lerp(-14f, 14f, (float)c / Columns), z = Mathf.Lerp(-6f, 8f, (float)r / Rows);
                vertices.Add(new Vector3(x, Height(x, z), z));
                uvs.Add(new Vector2(x, z) / 3f);
                if (r < Rows && c < Columns)
                {
                    int p = r * (Columns + 1) + c;
                    Quad(triangles, p, p + Columns + 1, p + 1, p + Columns + 2);
                }
            }
        }
        var soil = Material("Soil", Color.white, 0.12f, 0.8f, 1f);
        soil.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Models}/Soil.png"));
        var mesh = Save(Finish(vertices, uvs, triangles), "Field");
        var ground = Prop("Field", mesh, Vector3.zero, Vector3.one, World, soil);
        var collider = ground.AddComponent<MeshCollider>();
        collider.sharedMesh = mesh;
        var field = ground.AddComponent<Field>();
        field.ground = collider;
        Object.FindAnyObjectByType<FarmServer>().field = field;

        var pebble = Pebble();
        var stones = new List<Part>();
        for (int i = 0; i < 170; i++)
        {
            float x = Range(-11f, 11f), z = Range(-5f, 7f), size = Range(0.05f, 0.16f);
            var at = Matrix4x4.TRS(new Vector3(x, Height(x, z) + size * 0.1f, z), Quaternion.Euler(0f, Range(0f, 360f), 0f), new Vector3(size * 1.4f, size, size * 1.2f));
            stones.Add(new Part(pebble, at, Random.value < 0.7f ? 0 : 1));
        }
        Prop("Stones", Save(Merge(stones), "Stones"), Vector3.zero, Vector3.one, World, Material("Clod", Hex("8A5A38"), 0.15f, 0.8f, 1f), Material("Stone", Hex("A58C70"), 0.3f, 0.5f, 1f));
    }

    static void Scenery()
    {
        var blob = Save(Blob(40, 56), "Blob");
        var box = Save(RoundBox(0.12f), "RoundBox");

        // 새싹은 세 가지를 만들어 돌려 가며 심는다
        var greens = new[] { Material("Leaf_A", Hex("5F9A4C"), 0.3f, 0.4f, 1f), Material("Leaf_B", Hex("7CB55F"), 0.3f, 0.4f, 1f), Material("Leaf_C", Hex("97C973"), 0.3f, 0.4f, 1f) };
        var sprouts = new[] { SproutMesh(0), SproutMesh(1), SproutMesh(2) };
        var bed = Group("Sprouts");
        bed.gameObject.AddComponent<Sway>();
        void Sprout(float x, float z, float size)
        {
            var sprout = Prop("Sprout", sprouts[Random.Range(0, 3)], new Vector3(x, Height(x, z) - 0.03f, z), Vector3.one * size, bed, greens);
            sprout.transform.rotation = Quaternion.Euler(0f, Range(0f, 360f), 0f);
        }
        for (float x = -13f; x < 13f; x += Range(0.55f, 0.95f))
        {
            Sprout(x, 6.6f + Range(-0.25f, 0.25f), Range(0.8f, 1.35f));
        }
        for (int i = 0; i < 9; i++)
        {
            float z = Range(-1.5f, 5f);
            Sprout((Field.EdgeAt(z) + Range(0f, 0.6f)) * (i % 2 == 0 ? 1f : -1f), z, Range(0.55f, 0.85f));
        }
        // 카메라 바로 앞의 흐린 잎. 깊이감을 만든다.
        Sprout(-5.0f, -4.6f, 1.5f);
        Sprout(-4.0f, -4.9f, 1.2f);
        Sprout(5.0f, -4.7f, 1.4f);

        var grass = new[] { Material("Grass_A", Hex("86B565"), 0.12f, 0.55f, 9f), Material("Grass_B", Hex("9CC47A"), 0.12f, 0.45f, 7f), Material("Grass_C", Hex("AECF94"), 0.12f, 0.35f, 6f) };
        foreach (var h in Meadow)
        {
            Hill(blob, grass[0], h.x, 13f, h.y, h.z, 11f);
        }
        Hill(blob, grass[1], 1f, 19f, 17f, 3.4f, 7f);
        Hill(blob, grass[1], -17f, 21f, 15f, 4.6f, 8f);
        Hill(blob, grass[2], 17f, 27f, 20f, 6.4f, 9f);
        Hill(blob, grass[2], -5f, 31f, 22f, 6.2f, 9f);

        // 나무: 줄기 하나와 잎 뭉치 셋
        var tree = Save(Merge(new List<Part>
        {
            new(box, At(0f, 0.5f, 0f, 0.24f, 1.2f, 0.24f), 0),
            new(blob, At(0f, 1.55f, 0f, 1.35f, 1.3f, 1.25f), 1),
            new(blob, At(-0.3f, 2.0f, -0.1f, 0.95f, 0.95f, 0.95f), 2),
            new(blob, At(0.35f, 1.95f, 0.1f, 0.85f, 0.85f, 0.85f), 1),
        }), "Tree");
        var bark = new[] { Material("Trunk", Hex("8A6245"), 0.2f, 0.8f, 1f), Material("Crown_A", Hex("6FA658"), 0.2f, 1f, 2f), Material("Crown_B", Hex("88BB68"), 0.2f, 1f, 2f) };
        var trees = Group("Trees");
        trees.gameObject.AddComponent<Sway>().angle = 0.8f;
        foreach (var t in new[] { new Vector3(-8.4f, 1.2f, 11f), new Vector3(-7.0f, 1.5f, 11.6f), new Vector3(-5.9f, 1.0f, 10.6f), new Vector3(0.6f, 1.1f, 11.2f), new Vector3(1.7f, 1.45f, 12f), new Vector3(8.6f, 1.2f, 11f), new Vector3(9.9f, 1.55f, 11.8f) })
        {
            Prop("Tree", tree, new Vector3(t.x, MeadowHeight(t.x, t.z) - 0.15f, t.z), Vector3.one * t.y, trees, bark);
        }

        Barn(box, blob, 4.9f, 11.6f);

        var fence = new List<Part>();
        for (float x = -12f; x < 0f; x += 0.95f)
        {
            fence.Add(new Part(box, Matrix4x4.TRS(new Vector3(x, 0.75f, 8.1f), Quaternion.Euler(0f, 0f, Range(-3f, 3f)), new Vector3(0.2f, 1.15f, 0.16f)), 0));
        }
        fence.Add(new Part(box, At(-6.3f, 0.95f, 8f, 12f, 0.14f, 0.1f), 0));
        fence.Add(new Part(box, At(-6.3f, 0.6f, 8f, 12f, 0.14f, 0.1f), 0));
        Prop("Fence", Save(Merge(fence), "Fence"), Vector3.zero, Vector3.one, World, Material("Fence", Hex("F1E2C4"), 0.25f, 0.6f, 1f));

        var puffs = new List<Part>();
        foreach (var p in new[] { new Vector4(0f, 0f, 0f, 1.5f), new Vector4(-1.05f, -0.15f, 0.1f, 1.05f), new Vector4(1.1f, -0.12f, 0f, 1.15f), new Vector4(0.45f, 0.35f, 0.2f, 1.15f), new Vector4(-1.8f, -0.3f, 0f, 0.65f), new Vector4(1.9f, -0.3f, 0f, 0.7f) })
        {
            puffs.Add(new Part(blob, At(p.x, p.y, p.z, p.w, p.w * 0.85f, p.w * 0.8f), 0));
        }
        var cloud = Save(Merge(puffs), "Cloud");
        var white = Material("Cloud", Color.white, 0.1f, 0.5f, 2f);
        foreach (var c in new[] { new Vector4(-4.2f, 7.0f, 24f, 1.15f), new Vector4(3.2f, 7.4f, 28f, 1.3f), new Vector4(12f, 6.4f, 25f, 0.8f), new Vector4(-15f, 6.6f, 26f, 0.9f) })
        {
            var go = Prop("Cloud", cloud, c, Vector3.one * c.w, Group("Clouds"), white);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            go.AddComponent<Cloud>().speed = 0.12f + 0.1f * c.w;
        }
    }

    static Mesh SproutMesh(int variant)
    {
        var leaf = LeafMesh();
        var parts = new List<Part>();
        for (int i = 0; i < 9; i++)
        {
            bool inner = i >= 5;
            float yaw = i * 72f + (inner ? 36f : 0f) + Range(-12f, 12f);
            var turn = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(inner ? Range(8f, 22f) : Range(42f, 58f), 0f, 0f);
            parts.Add(new Part(leaf, Matrix4x4.TRS(Vector3.zero, turn, Vector3.one * (inner ? Range(0.75f, 0.95f) : Range(0.6f, 0.8f))), inner ? 2 - i % 2 : i % 2));
        }
        return Save(Merge(parts), $"Sprout_{variant}");
    }

    // 밭 바로 뒤의 낮은 언덕들 (가운데 x, 폭, 높이)
    static Vector3[] Meadow => new[] { new Vector3(0f, 48f, 1.5f), new Vector3(-8f, 15f, 2.0f), new Vector3(8.5f, 17f, 2.3f) };

    static float MeadowHeight(float x, float z)
    {
        float top = 0f;
        foreach (var h in Meadow)
        {
            float a = (x - h.x) / (h.y / 2f), b = (z - 13f) / 5.5f;
            top = Mathf.Max(top, h.z * Mathf.Sqrt(Mathf.Max(0f, 1f - a * a - b * b)) - 0.4f);
        }
        return top;
    }

    static void Hill(Mesh blob, Material material, float x, float z, float width, float height, float depth)
    {
        Prop("Hill", blob, new Vector3(x, -0.4f, z), new Vector3(width, height * 2f, depth), Group("Hills"), material);
    }

    static void Barn(Mesh box, Mesh blob, float x, float z)
    {
        var red = Material("Barn_Red", Hex("D86B4F"), 0.3f, 0.5f, 1f);
        var dark = Material("Barn_Roof", Hex("8A4437"), 0.3f, 0.5f, 1f);
        var cream = Material("Barn_Cream", Hex("F6E8CD"), 0.3f, 0.4f, 1f);
        Part Beam(int slot, float px, float py, float pz, float sx, float sy, float sz, float roll = 0f)
        {
            return new Part(box, Matrix4x4.TRS(new Vector3(px, py, pz), Quaternion.Euler(0f, 0f, roll), new Vector3(sx, sy, sz)), slot);
        }
        var mesh = Save(Merge(new List<Part>
        {
            Beam(0, 0f, 0.8f, 0f, 2.4f, 1.7f, 2.2f),             // 벽
            Beam(0, 0f, 1.62f, 0f, 1.55f, 1.55f, 2.18f, 45f),    // 지붕 아래 세모
            Beam(1, -0.72f, 2.05f, -0.05f, 2.0f, 0.2f, 2.6f, 45f),
            Beam(1, 0.72f, 2.05f, -0.05f, 2.0f, 0.2f, 2.6f, -45f),
            Beam(2, 0f, 0.6f, -1.1f, 1.0f, 1.15f, 0.12f),        // 문
            Beam(0, 0f, 0.6f, -1.18f, 1.35f, 0.12f, 0.08f, 48f),
            Beam(0, 0f, 0.6f, -1.18f, 1.35f, 0.12f, 0.08f, -48f),
        }), "Barn");
        var barn = Prop("Barn", mesh, new Vector3(x, MeadowHeight(x, z - 1.1f) - 0.12f, z), Vector3.one, World, red, dark, cream).transform;

        // 밤에 불이 켜지는 창문과 문 앞을 비추는 등
        var glass = Material("Barn_Window", Hex("F6E8CD"), 0.3f, 0.4f, 1f);
        Glowing(glass);
        var window = Prop("Window", blob, barn.position + new Vector3(0f, 1.75f, -1.1f), new Vector3(0.42f, 0.42f, 0.14f), barn, glass);
        var lamp = new GameObject("Lamp").AddComponent<Light>();
        lamp.transform.SetParent(barn, false);
        lamp.transform.localPosition = new Vector3(0f, 1.7f, -1.9f);
        lamp.type = LightType.Point;
        lamp.color = Hex("FFB868");
        lamp.range = 6f;
        var day = Object.FindAnyObjectByType<DayCycle>();
        day.lamp = lamp;
        day.lampWindow = window.GetComponent<Renderer>();
    }

    // ---------- 파티클에 쓰는 모델
    static void EffectModels()
    {
        Pebble();
        var petals = new[] { Hex("FFC6D9"), Hex("FFE27A"), Hex("FFFFFF"), Hex("CDB8FF") };
        for (int i = 0; i < petals.Length; i++)
        {
            Save(FlowerMesh(petals[i]), $"Flower_{i}");
        }
        // 꽃잎 색은 메시의 꼭짓점 색이라, 꼭짓점 색을 쓰는 파티클 셰이더로 그린다
        Asset($"{Materials}/Flower.mat", () => new Material(Shader.Find("Universal Render Pipeline/Particles/Simple Lit")));
    }

    static Mesh Pebble()
    {
        return Save(Blob(8, 12), "Pebble");
    }

    // 뿌리가 원점인 꽃 한 송이. 카메라 쪽으로 얼굴을 기울인다.
    static Mesh FlowerMesh(Color petal)
    {
        var small = Blob(8, 12);
        var leaf = LeafMesh();
        var green = Hex("6BA653");
        var parts = new List<Part>
        {
            new(small, At(0f, 0.24f, 0f, 0.05f, 0.52f, 0.05f), 0, green),
            new(leaf, Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(50f, 70f, 0f), Vector3.one * 0.32f), 0, green),
            new(leaf, Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(50f, 250f, 0f), Vector3.one * 0.32f), 0, green),
        };
        var head = Matrix4x4.TRS(new Vector3(0f, 0.5f, -0.02f), Quaternion.Euler(-55f, 0f, 0f), Vector3.one);
        for (int i = 0; i < 6; i++)
        {
            var turn = Quaternion.Euler(0f, i * 60f, 0f);
            parts.Add(new Part(small, head * Matrix4x4.TRS(turn * new Vector3(0f, 0f, 0.15f), turn, new Vector3(0.15f, 0.06f, 0.2f)), 0, petal));
        }
        parts.Add(new Part(small, head * At(0f, 0.03f, 0f, 0.15f, 0.1f, 0.15f), 0, Hex("F2A73B")));
        return Merge(parts);
    }

    // ---------- 메시
    // 울퉁불퉁한 지름 1짜리 공
    static Mesh Blob(int rows, int around)
    {
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        for (int r = 0; r <= rows; r++)
        {
            for (int a = 0; a <= around; a++)
            {
                float tall = Mathf.PI * r / rows, turn = 2f * Mathf.PI * a / around;
                var n = new Vector3(Mathf.Sin(tall) * Mathf.Cos(turn), Mathf.Cos(tall), Mathf.Sin(tall) * Mathf.Sin(turn));
                float lump = Mathf.PerlinNoise(n.x * 1.6f + 7f, n.y * 1.6f + n.z * 1.2f + 3f) - 0.5f;
                vertices.Add(n * (0.5f + lump * 0.07f));
                uvs.Add(new Vector2(2f * a / around, (float)r / rows));
                if (r < rows && a < around)
                {
                    int p = r * (around + 1) + a;
                    Quad(triangles, p, p + 1, p + around + 1, p + around + 2);
                }
            }
        }
        var mesh = Finish(vertices, uvs, triangles);
        // 이음매가 보이지 않게 양 끝의 방향을 맞춘다
        var normals = mesh.normals;
        for (int r = 0; r <= rows; r++)
        {
            int first = r * (around + 1), last = first + around;
            normals[first] = normals[last] = (normals[first] + normals[last]).normalized;
        }
        mesh.normals = normals;
        mesh.RecalculateTangents();
        return mesh;
    }

    // 뿌리가 원점이고 위로 자라며 앞으로 휘는 도톰한 잎
    static Mesh LeafMesh()
    {
        const int Rows = 16, Around = 14;
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        for (int r = 0; r <= Rows; r++)
        {
            float t = (float)r / Rows;
            float width = 0.2f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.8f))), 0.8f) + (r == 0 ? 0.03f : 0f);
            for (int a = 0; a < Around; a++)
            {
                float angle = 2f * Mathf.PI * a / Around;
                float x = Mathf.Cos(angle) * width;
                float fold = Mathf.Abs(x) * 0.35f; // 가운데 줄기를 따라 살짝 접힌다
                vertices.Add(new Vector3(x, t, Mathf.Sin(angle) * width * 0.2f + t * t * 0.28f - fold));
                uvs.Add(new Vector2(x + 0.5f, t));
                if (r < Rows)
                {
                    int p = r * Around + a, q = r * Around + (a + 1) % Around;
                    Quad(triangles, p, p + Around, q, q + Around);
                }
            }
        }
        return Finish(vertices, uvs, triangles);
    }

    // 모서리가 둥근 1×1×1 상자. 크기를 늘려 쓰면 모서리도 같이 늘어난다.
    static Mesh RoundBox(float radius)
    {
        const int Steps = 12;
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        foreach (var normal in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
        {
            var u = new Vector3(normal.y, normal.z, normal.x);
            var v = Vector3.Cross(normal, u);
            int start = vertices.Count;
            for (int i = 0; i <= Steps; i++)
            {
                for (int k = 0; k <= Steps; k++)
                {
                    // 둥근 모서리에 점이 몰리게
                    float a = Mathf.Sin(((float)i / Steps - 0.5f) * Mathf.PI) * 0.5f, b = Mathf.Sin(((float)k / Steps - 0.5f) * Mathf.PI) * 0.5f;
                    var p = normal * 0.5f + u * a + v * b;
                    float limit = 0.5f - radius;
                    var inner = new Vector3(Mathf.Clamp(p.x, -limit, limit), Mathf.Clamp(p.y, -limit, limit), Mathf.Clamp(p.z, -limit, limit));
                    vertices.Add(inner + (p - inner).normalized * radius);
                    uvs.Add(new Vector2(a + 0.5f, b + 0.5f));
                    if (i < Steps && k < Steps)
                    {
                        int q = start + i * (Steps + 1) + k;
                        Quad(triangles, q, q + Steps + 1, q + 1, q + Steps + 2);
                    }
                }
            }
        }
        var mesh = Finish(vertices, uvs, triangles);
        var normals = new Vector3[vertices.Count];
        for (int i = 0; i < normals.Length; i++)
        {
            float limit = 0.5f - radius;
            var p = vertices[i];
            normals[i] = (p - new Vector3(Mathf.Clamp(p.x, -limit, limit), Mathf.Clamp(p.y, -limit, limit), Mathf.Clamp(p.z, -limit, limit))).normalized;
        }
        mesh.normals = normals;
        mesh.RecalculateTangents();
        return mesh;
    }

    static void Quad(List<int> triangles, int a, int b, int c, int d)
    {
        triangles.AddRange(new[] { a, b, c, b, d, c });
    }

    static Mesh Finish(List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
    {
        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    // 여러 메시를 하나로 합칠 때의 한 조각. slot은 재질 번호.
    readonly struct Part
    {
        public readonly Mesh mesh;
        public readonly Matrix4x4 at;
        public readonly int slot;
        public readonly Color color;

        public Part(Mesh mesh, Matrix4x4 at, int slot, Color? color = null)
        {
            this.mesh = mesh;
            this.at = at;
            this.slot = slot;
            this.color = color ?? Color.white;
        }
    }

    static Matrix4x4 At(float x, float y, float z, float width, float height, float depth)
    {
        return Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.identity, new Vector3(width, height, depth));
    }

    static Mesh Merge(List<Part> parts)
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var colors = new List<Color>();
        var triangles = new List<List<int>>();
        foreach (var part in parts)
        {
            while (triangles.Count <= part.slot)
            {
                triangles.Add(new List<int>());
            }
            int start = vertices.Count;
            var turn = part.at.inverse.transpose; // 찌그러뜨려도 방향이 맞게
            foreach (var v in part.mesh.vertices)
            {
                vertices.Add(part.at.MultiplyPoint3x4(v));
                colors.Add(part.color);
            }
            foreach (var n in part.mesh.normals)
            {
                normals.Add(turn.MultiplyVector(n).normalized);
            }
            uvs.AddRange(part.mesh.uv);
            foreach (int t in part.mesh.triangles)
            {
                triangles[part.slot].Add(start + t);
            }
        }
        var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetColors(colors);
        mesh.subMeshCount = triangles.Count;
        for (int i = 0; i < triangles.Count; i++)
        {
            mesh.SetTriangles(triangles[i], i);
        }
        mesh.RecalculateTangents();
        return mesh;
    }

    // ---------- 재질과 그림
    static void MakeTextures()
    {
        // 정수 배 주기의 물결을 겹쳐 이어 붙여도 티가 안 나는 울퉁불퉁함을 만든다
        const int Size = 512;
        var waves = new List<Vector4>();
        for (int i = 0; i < 90; i++)
        {
            float f = Mathf.Pow(2f, Range(1f, 5.6f)), turn = Range(0f, Mathf.PI * 2f);
            waves.Add(new Vector4(Mathf.Round(Mathf.Cos(turn) * f), Mathf.Round(Mathf.Sin(turn) * f), Range(0f, Mathf.PI * 2f), 1f / f));
        }
        var height = new float[Size * Size];
        for (int i = 0; i < height.Length; i++)
        {
            float u = (i % Size) / (float)Size * Mathf.PI * 2f, v = (i / Size) / (float)Size * Mathf.PI * 2f;
            foreach (var w in waves)
            {
                height[i] += Mathf.Sin(u * w.x + v * w.y + w.z) * w.w;
            }
        }
        var clay = new Color[height.Length];
        var soil = new Color[height.Length];
        Color low = Hex("664632"), high = Hex("8E6749");
        for (int i = 0; i < height.Length; i++)
        {
            int x = i % Size, y = i / Size;
            float dx = height[y * Size + (x + 1) % Size] - height[y * Size + (x + Size - 1) % Size];
            float dy = height[(y + 1) % Size * Size + x] - height[(y + Size - 1) % Size * Size + x];
            var n = new Vector3(-dx * 1.6f, -dy * 1.6f, 1f).normalized;
            clay[i] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f);
            soil[i] = Color.Lerp(low, high, Mathf.Clamp01(0.5f + height[i] * 0.16f));
        }
        SaveTexture("Clay", clay, Size, TextureImporterType.NormalMap);
        SaveTexture("Soil", soil, Size, TextureImporterType.Default);
    }

    static void SaveTexture(string name, Color[] pixels, int size, TextureImporterType type)
    {
        var path = $"{Models}/{name}.png";
        if (File.Exists(path))
        {
            return;
        }
        var texture = new Texture2D(size, size, TextureFormat.RGB24, false);
        texture.SetPixels(pixels);
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = type;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.anisoLevel = 8;
        importer.SaveAndReimport();
    }

    static Material Material(string name, Color color, float smoothness, float bump, float tiling)
    {
        var material = Asset($"{Materials}/{name}.mat", () => new Material(Shader.Find("Universal Render Pipeline/Lit")));
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", 0f);
        // 표면의 울퉁불퉁함은 세부 노멀로 넣는다. 그래야 그림과 다른 배율로 되풀이할 수 있다.
        material.SetTexture("_DetailNormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Models}/Clay.png"));
        material.SetFloat("_DetailNormalMapScale", bump);
        material.SetTextureScale("_DetailAlbedoMap", Vector2.one * tiling);
        material.EnableKeyword("_DETAIL_MULX2");
        material.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(material);
        return material;
    }

    // ---------- 도우미
    static Transform World => GameObject.Find("World").transform;

    static void Prepare()
    {
        foreach (var path in new[] { Models, Materials })
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'), System.IO.Path.GetFileName(path));
            }
        }
        MakeTextures();
    }

    static T Asset<T>(string path, System.Func<T> make) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            asset = make();
            AssetDatabase.CreateAsset(asset, path);
        }
        return asset;
    }

    static Mesh Save(Mesh mesh, string name)
    {
        mesh.name = name;
        var path = $"{Models}/{name}.asset";
        var asset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (asset == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        // 같은 파일에 덮어써 연결을 지킨다. CopySerialized는 화면에 반영되지 않아 값을 직접 옮긴다.
        asset.Clear();
        asset.indexFormat = mesh.indexFormat;
        asset.vertices = mesh.vertices;
        asset.normals = mesh.normals;
        asset.tangents = mesh.tangents;
        asset.uv = mesh.uv;
        asset.colors = mesh.colors;
        asset.subMeshCount = mesh.subMeshCount;
        for (int i = 0; i < mesh.subMeshCount; i++)
        {
            asset.SetTriangles(mesh.GetTriangles(i), i);
        }
        asset.RecalculateBounds();
        EditorUtility.SetDirty(asset);
        return asset;
    }

    static GameObject Prop(string name, Mesh mesh, Vector3 position, Vector3 scale, Transform parent, params Material[] materials)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterials = materials;
        go.transform.SetParent(parent, true);
        go.transform.position = position;
        go.transform.localScale = scale;
        return go;
    }

    static Transform Group(string name)
    {
        var group = World.Find(name);
        if (group == null)
        {
            group = new GameObject(name).transform;
            group.SetParent(World, false);
        }
        return group;
    }

    static float Range(float a, float b)
    {
        return Random.Range(a, b);
    }

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var color);
        return color;
    }
}
