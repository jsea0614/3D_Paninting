using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Wonju.CharacterShared.Editor
{
    /// <summary>
    /// 실제 장식 모델이 나오기 전까지 쓸 임시 장식 5종을 기본 도형으로 만들고 AccessoryDatabase를 채웁니다.
    /// 장식마다 도형을 재질별 서브메쉬 하나로 합쳐 렌더러 1개로 만듭니다 (Quest에서 아바타 20명 × 장식 5개).
    /// 실제 모델로 바꿀 때는 DB 항목의 prefab만 교체하고 itemId는 그대로 둡니다.
    /// </summary>
    public static class AccessoryPlaceholderBuilder
    {
        const string Root = "Packages/com.wonju.character-shared/Runtime/Accessories";
        public const string DatabasePath = "Packages/com.wonju.character-shared/Runtime/AccessoryDatabase.asset";
        // 3D_Paninting 저장소의 Contract/. 패키지를 file:로 참조하는 PaintWorld에서 빌드해도 같은 파일을 씁니다.
        static string ItemIdsPath => Path.GetFullPath(Path.Combine(
            UnityEditor.PackageManager.PackageInfo.FindForAssetPath(DatabasePath).resolvedPath, "../../Contract/item_ids.json"));

        readonly struct Part
        {
            public readonly PrimitiveType Type;
            public readonly string Color;
            public readonly Vector3 Position, Rotation, Scale;

            public Part(PrimitiveType type, string color, Vector3 position, Vector3 scale, Vector3 rotation = default)
            {
                Type = type;
                Color = color;
                Position = position;
                Scale = scale;
                Rotation = rotation;
            }
        }

        static readonly Dictionary<string, Color> Colors = new()
        {
            ["Red"] = new Color(0.86f, 0.2f, 0.2f),
            ["Cream"] = new Color(0.98f, 0.93f, 0.8f),
            ["Dark"] = new Color(0.12f, 0.13f, 0.16f),
            ["Gold"] = new Color(0.98f, 0.76f, 0.18f),
            ["Blue"] = new Color(0.2f, 0.45f, 0.85f),
            ["Purple"] = new Color(0.55f, 0.3f, 0.8f),
            ["Yellow"] = new Color(1f, 0.9f, 0.3f),
            ["White"] = new Color(0.97f, 0.97f, 0.97f),
            ["Pink"] = new Color(1f, 0.62f, 0.75f),
            ["Brown"] = new Color(0.55f, 0.36f, 0.22f),
            ["Cyan"] = new Color(0.25f, 0.8f, 0.95f),
            ["Orange"] = new Color(1f, 0.55f, 0.15f),
        };

        // 단위 m. 원점 = 본에 붙는 지점. 원통 기본 높이 2, 반지름 0.5 / 구 지름 1 / 상자 1.
        static (string id, string name, string[] bones, Vector3 pos, Vector3 rot, Part[] parts)[] Specs() => new[]
        {
            ("hat_01", "모자", new[] { "Head" }, new Vector3(0f, 0.25f, 0f), Vector3.zero, new[]
            {
                new Part(PrimitiveType.Cylinder, "Red", new Vector3(0f, 0.01f, 0f), new Vector3(0.36f, 0.01f, 0.36f)),
                new Part(PrimitiveType.Cylinder, "Red", new Vector3(0f, 0.08f, 0f), new Vector3(0.24f, 0.07f, 0.24f)),
                new Part(PrimitiveType.Cylinder, "Cream", new Vector3(0f, 0.035f, 0f), new Vector3(0.245f, 0.015f, 0.245f)),
            }),
            ("glasses_01", "안경", new[] { "Head" }, new Vector3(0f, 0.14f, 0.16f), Vector3.zero, new[]
            {
                new Part(PrimitiveType.Cylinder, "Dark", new Vector3(-0.05f, 0f, 0f), new Vector3(0.07f, 0.004f, 0.07f), new Vector3(90f, 0f, 0f)),
                new Part(PrimitiveType.Cylinder, "Dark", new Vector3(0.05f, 0f, 0f), new Vector3(0.07f, 0.004f, 0.07f), new Vector3(90f, 0f, 0f)),
                new Part(PrimitiveType.Cube, "Dark", new Vector3(0f, 0.005f, 0f), new Vector3(0.035f, 0.008f, 0.008f)),
                new Part(PrimitiveType.Cube, "Dark", new Vector3(-0.088f, 0.005f, -0.06f), new Vector3(0.008f, 0.008f, 0.12f)),
                new Part(PrimitiveType.Cube, "Dark", new Vector3(0.088f, 0.005f, -0.06f), new Vector3(0.008f, 0.008f, 0.12f)),
            }),
            ("backpack_01", "가방", new[] { "Chest", "Hips" }, new Vector3(0f, 0.07f, -0.1f), Vector3.zero, new[]
            {
                new Part(PrimitiveType.Cube, "Blue", new Vector3(0f, 0f, -0.04f), new Vector3(0.2f, 0.22f, 0.08f)),
                new Part(PrimitiveType.Cube, "Yellow", new Vector3(0f, -0.05f, -0.09f), new Vector3(0.14f, 0.08f, 0.02f)),
                new Part(PrimitiveType.Cube, "Dark", new Vector3(0f, 0.115f, -0.04f), new Vector3(0.08f, 0.01f, 0.03f)),
            }),
            ("crown_01", "왕관", new[] { "Head" }, new Vector3(0f, 0.27f, 0f), Vector3.zero, CrownParts()),
            ("wand_01", "요술봉", new[] { "Right_Hand_Socket", "Left_Hand_Socket" }, Vector3.zero, new Vector3(90f, 0f, 0f), new[]
            {
                new Part(PrimitiveType.Cylinder, "Purple", new Vector3(0f, 0.06f, 0f), new Vector3(0.016f, 0.12f, 0.016f)),
                new Part(PrimitiveType.Sphere, "Yellow", new Vector3(0f, 0.2f, 0f), new Vector3(0.055f, 0.055f, 0.055f)),
                new Part(PrimitiveType.Cube, "Yellow", new Vector3(0f, 0.2f, 0f), new Vector3(0.05f, 0.05f, 0.012f), new Vector3(0f, 0f, 45f)),
            }),
            ("bunny_ears_01", "토끼 귀", new[] { "Head" }, new Vector3(0f, 0.24f, -0.02f), Vector3.zero, new[]
            {
                new Part(PrimitiveType.Sphere, "White", new Vector3(-0.06f, 0.12f, 0f), new Vector3(0.06f, 0.24f, 0.035f), new Vector3(0f, 0f, 12f)),
                new Part(PrimitiveType.Sphere, "White", new Vector3(0.06f, 0.12f, 0f), new Vector3(0.06f, 0.24f, 0.035f), new Vector3(0f, 0f, -12f)),
                new Part(PrimitiveType.Sphere, "Pink", new Vector3(-0.06f, 0.12f, 0.012f), new Vector3(0.035f, 0.18f, 0.02f), new Vector3(0f, 0f, 12f)),
                new Part(PrimitiveType.Sphere, "Pink", new Vector3(0.06f, 0.12f, 0.012f), new Vector3(0.035f, 0.18f, 0.02f), new Vector3(0f, 0f, -12f)),
            }),
            ("bear_ears_01", "곰 귀", new[] { "Head" }, new Vector3(0f, 0.22f, -0.02f), Vector3.zero, new[]
            {
                new Part(PrimitiveType.Sphere, "Brown", new Vector3(-0.12f, 0.03f, 0f), new Vector3(0.09f, 0.09f, 0.04f)),
                new Part(PrimitiveType.Sphere, "Brown", new Vector3(0.12f, 0.03f, 0f), new Vector3(0.09f, 0.09f, 0.04f)),
                new Part(PrimitiveType.Sphere, "Cream", new Vector3(-0.12f, 0.03f, 0.012f), new Vector3(0.05f, 0.05f, 0.025f)),
                new Part(PrimitiveType.Sphere, "Cream", new Vector3(0.12f, 0.03f, 0.012f), new Vector3(0.05f, 0.05f, 0.025f)),
            }),
            ("halo_01", "천사 링", new[] { "Head" }, new Vector3(0f, 0.33f, 0f), Vector3.zero, HaloParts()),
            ("wings_01", "날개", new[] { "Chest" }, new Vector3(0f, 0.1f, -0.12f), Vector3.zero, WingParts()),
            ("water_gun_01", "물총", new[] { "Right_Hand_Socket", "Left_Hand_Socket" }, Vector3.zero, new Vector3(90f, 0f, 0f), new[]
            {
                new Part(PrimitiveType.Cube, "Cyan", new Vector3(0f, 0.1f, 0.04f), new Vector3(0.05f, 0.08f, 0.16f)),
                new Part(PrimitiveType.Sphere, "Cyan", new Vector3(0f, 0.15f, 0.01f), new Vector3(0.07f, 0.07f, 0.07f)),
                new Part(PrimitiveType.Cylinder, "Orange", new Vector3(0f, 0.1f, 0.15f), new Vector3(0.025f, 0.04f, 0.025f), new Vector3(90f, 0f, 0f)),
                new Part(PrimitiveType.Cube, "Orange", new Vector3(0f, 0.03f, 0f), new Vector3(0.04f, 0.09f, 0.045f), new Vector3(-15f, 0f, 0f)),
                new Part(PrimitiveType.Cube, "Yellow", new Vector3(0f, 0.19f, 0.01f), new Vector3(0.03f, 0.04f, 0.03f)),
            }),
        };

        static Part[] HaloParts()
        {
            var parts = new List<Part>();
            for (int i = 0; i < 16; i++)
            {
                // 원 둘레를 따라 짧은 원통 16개 (축이 접선 방향)
                float a = i * Mathf.PI * 2f / 16f;
                parts.Add(new Part(PrimitiveType.Cylinder, "Gold", new Vector3(Mathf.Sin(a) * 0.1f, 0f, Mathf.Cos(a) * 0.1f),
                    new Vector3(0.03f, 0.022f, 0.03f), new Vector3(0f, a * Mathf.Rad2Deg, 90f)));
            }
            return parts.ToArray();
        }

        static Part[] WingParts()
        {
            var parts = new List<Part>();
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < 3; i++)
                {
                    // 깃털 3장: 위에서 아래로 짧아지며 바깥쪽 끝이 들린다
                    float len = 0.26f - i * 0.05f;
                    parts.Add(new Part(PrimitiveType.Sphere, "White",
                        new Vector3(side * (0.06f + len * 0.45f), 0.08f - i * 0.05f, -0.02f - i * 0.005f),
                        new Vector3(len, 0.07f, 0.025f), new Vector3(0f, side * -15f, side * (30f - i * 12f))));
                }
            return parts.ToArray();
        }

        // Daniel Mistage 에셋을 구워 만드는 장식. 원본 프리팹은 PaintWorld 프로젝트(Assets/Daniel Mistage)에만 있으므로
        // 원본이 없는 프로젝트(3D_Paninting)에서 빌드하면 이미 구운 메쉬(Meshes/{id}.asset)를 그대로 씁니다.
        const string DanielRoot = "Assets/Daniel Mistage/Stylized Fantasy Armory/Prefabs/";
        const string DanielProps = DanielRoot + "Extra Content/";
        const int MaxTriangles = 1500;

        enum Anchor { BoundsBottom, RootBone, Origin }

        // source: 원본 프리팹, anchor + offset: 원본에서 본에 붙는 점, scale·bakeRot: 굽는 크기·회전 (원본 → 장식 원점 기준).
        static (string id, string name, string[] bones, Vector3 pos, Vector3 rot, string source, Anchor anchor, Vector3 offset, float scale, Vector3 bakeRot)[] ModelSpecs() => new[]
        {
            ("cat_ears_01", "고양이 귀", new[] { "Head" }, new Vector3(0f, 0.25f, 0f), Vector3.zero,
                DanielProps + "Fantasy Female Character Hetalia - Props/Cat Ears/Cat_Ears_White.prefab", Anchor.BoundsBottom, Vector3.zero, 1.3f, Vector3.zero),
            ("devil_horns_01", "악마 뿔", new[] { "Head" }, new Vector3(0f, 0.22f, 0.02f), Vector3.zero,
                DanielProps + "Fantasy Female Character Leona - Props/Demon Horns/Demon_Horns.prefab", Anchor.BoundsBottom, Vector3.zero, 0.7f, Vector3.zero),
            ("cat_tail_01", "고양이 꼬리", new[] { "Hips" }, new Vector3(0f, -0.02f, -0.12f), Vector3.zero,
                DanielProps + "Fantasy Female Character Hetalia - Props/Cat Tails/Cat_Tail_White.prefab", Anchor.RootBone, Vector3.zero, 0.6f, Vector3.zero),
            ("devil_tail_01", "악마 꼬리", new[] { "Hips" }, new Vector3(0f, -0.02f, -0.12f), Vector3.zero,
                DanielProps + "Fantasy Female Character Leona - Props/Demon Tail/Demon_Tail.prefab", Anchor.RootBone, Vector3.zero, 0.3f, Vector3.zero),
            ("sword_01", "검", new[] { "Right_Hand_Socket", "Left_Hand_Socket" }, Vector3.zero, new Vector3(90f, 0f, 0f),
                DanielRoot + "Weapons and Shields/Swords/Sword.001.prefab", Anchor.Origin, new Vector3(0f, 0.12f, 0f), 0.7f, Vector3.zero),
            ("staff_01", "마법 지팡이", new[] { "Right_Hand_Socket", "Left_Hand_Socket" }, Vector3.zero, new Vector3(90f, 0f, 0f),
                DanielProps + "Fantasy Herbalism Pack - Props/Staff.prefab", Anchor.Origin, Vector3.zero, 0.45f, Vector3.zero),
        };

        static Part[] CrownParts()
        {
            var parts = new List<Part>
            {
                new(PrimitiveType.Cylinder, "Gold", new Vector3(0f, 0.03f, 0f), new Vector3(0.2f, 0.03f, 0.2f)),
            };
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                parts.Add(new Part(PrimitiveType.Cube, "Gold", new Vector3(Mathf.Sin(a) * 0.085f, 0.075f, Mathf.Cos(a) * 0.085f),
                    new Vector3(0.03f, 0.03f, 0.03f), new Vector3(45f, a * Mathf.Rad2Deg, 45f)));
            }
            parts.Add(new Part(PrimitiveType.Sphere, "Red", new Vector3(0f, 0.035f, 0.1f), new Vector3(0.025f, 0.025f, 0.025f)));
            return parts.ToArray();
        }

        [MenuItem("Tools/Character/Build Placeholder Accessories")]
        static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            Directory.CreateDirectory(Path.GetFullPath(Root + "/Meshes"));
            Directory.CreateDirectory(Path.GetFullPath(Root + "/Materials"));
            AssetDatabase.Refresh();

            var materials = Colors.ToDictionary(c => c.Key, c => MaterialFor(c.Key, c.Value));
            var primitives = new Dictionary<PrimitiveType, Mesh>();
            Mesh PrimitiveMesh(PrimitiveType type)
            {
                if (!primitives.TryGetValue(type, out var mesh))
                {
                    if (type == PrimitiveType.Sphere)
                        return primitives[type] = LowPolySphere(12, 8); // 기본 구는 768삼각형이라 장식 1,500 제한에 걸림
                    var temp = GameObject.CreatePrimitive(type);
                    mesh = temp.GetComponent<MeshFilter>().sharedMesh;
                    Object.DestroyImmediate(temp);
                    primitives[type] = mesh;
                }
                return mesh;
            }

            var definitions = new List<AccessoryDatabase.Definition>();
            foreach (var spec in Specs())
            {
                var colorOrder = spec.parts.Select(p => p.Color).Distinct().ToList();
                var perMaterial = colorOrder.Select(color =>
                {
                    var combine = spec.parts.Where(p => p.Color == color).Select(p => new CombineInstance
                    {
                        mesh = PrimitiveMesh(p.Type),
                        transform = Matrix4x4.TRS(p.Position, Quaternion.Euler(p.Rotation), p.Scale),
                    }).ToArray();
                    var m = new Mesh();
                    m.CombineMeshes(combine, true, true);
                    return m;
                }).ToList();

                var mesh = new Mesh { name = spec.id };
                mesh.CombineMeshes(perMaterial.Select(m => new CombineInstance { mesh = m, transform = Matrix4x4.identity }).ToArray(), false, false);
                mesh.RecalculateBounds();
                perMaterial.ForEach(Object.DestroyImmediate);
                mesh = SaveMesh(mesh, $"{Root}/Meshes/{spec.id}.asset");

                var go = new GameObject(spec.id);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = colorOrder.Select(c => materials[c]).ToArray();
                var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{Root}/{spec.id}.prefab");
                Object.DestroyImmediate(go);

                definitions.Add(new AccessoryDatabase.Definition
                {
                    itemId = spec.id,
                    displayName = spec.name,
                    prefab = prefab,
                    allowedBones = spec.bones,
                    defaultPosition = spec.pos,
                    defaultRotation = spec.rot,
                    defaultScale = 1f,
                });
            }

            var danielMaterial = DanielMaterial();
            foreach (var spec in ModelSpecs())
            {
                var meshPath = $"{Root}/Meshes/{spec.id}.asset";
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(spec.source);
                Mesh mesh;
                if (source != null)
                {
                    mesh = BakeModel(source, spec.anchor, spec.offset, spec.scale, spec.bakeRot);
                    mesh.name = spec.id;
                    int tris = mesh.triangles.Length / 3;
                    if (tris > MaxTriangles)
                        Debug.LogWarning($"[AccessoryPlaceholderBuilder] {spec.id}: 삼각형 {tris}개 > {MaxTriangles}");
                    mesh = SaveMesh(mesh, meshPath);
                }
                else
                {
                    mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                    if (mesh == null)
                    {
                        Debug.LogWarning($"[AccessoryPlaceholderBuilder] {spec.id}: 원본({spec.source})도 구운 메쉬도 없어 건너뜁니다. PaintWorld 프로젝트에서 빌드하세요.");
                        continue;
                    }
                }

                var go = new GameObject(spec.id);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = danielMaterial;
                var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{Root}/{spec.id}.prefab");
                Object.DestroyImmediate(go);

                definitions.Add(new AccessoryDatabase.Definition
                {
                    itemId = spec.id,
                    displayName = spec.name,
                    prefab = prefab,
                    allowedBones = spec.bones,
                    defaultPosition = spec.pos,
                    defaultRotation = spec.rot,
                    defaultScale = 1f,
                });
            }

            var db = AssetDatabase.LoadAssetAtPath<AccessoryDatabase>(DatabasePath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<AccessoryDatabase>();
                AssetDatabase.CreateAsset(db, DatabasePath);
            }
            // 아이콘처럼 사람이 넣은 값은 같은 itemId면 유지합니다.
            foreach (var d in definitions)
                d.icon = db.Find(d.itemId)?.icon;
            db.SetItems(definitions);
            ApplyPrices(db);
            AssetDatabase.SaveAssets();
            // 새로 만든 메쉬를 참조하는 프리팹이 메모리에서 참조를 잃는 경우가 있어(file: 패키지) 디스크에서 다시 읽는다
            AssetDatabase.ImportAsset(Root, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);

            ExportItemIds(db);
            return $"[AccessoryPlaceholderBuilder] 임시 장식 {definitions.Count}종: {string.Join(", ", definitions.Select(d => d.itemId))} → {DatabasePath}, {ItemIdsPath}";
        }

        static Mesh LowPolySphere(int segments, int rings)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float v = Mathf.PI * r / rings;
                for (int sIdx = 0; sIdx <= segments; sIdx++)
                {
                    float u = Mathf.PI * 2f * sIdx / segments;
                    verts.Add(new Vector3(Mathf.Sin(v) * Mathf.Cos(u), Mathf.Cos(v), Mathf.Sin(v) * Mathf.Sin(u)) * 0.5f);
                }
            }
            int row = segments + 1;
            for (int r = 0; r < rings; r++)
                for (int sIdx = 0; sIdx < segments; sIdx++)
                {
                    int a = r * row + sIdx, b = a + row;
                    if (r != 0) tris.AddRange(new[] { a, b, a + 1 });
                    if (r != rings - 1) tris.AddRange(new[] { a + 1, b, b + 1 });
                }
            var mesh = new Mesh { name = "LowPolySphere" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, verts.ConvertAll(p => Vector2.zero));
            mesh.RecalculateNormals();
            return mesh;
        }

        static Mesh SaveMesh(Mesh mesh, string meshPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, meshPath);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        /// <summary>원본 프리팹의 모든 렌더러(스킨 메쉬는 지금 자세로 구움)를 서브메쉬 하나로 합칩니다. 모두 같은 아틀라스 재질이라고 봅니다.</summary>
        static Mesh BakeModel(GameObject source, Anchor anchor, Vector3 offset, float scale, Vector3 bakeRot)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(source);
            inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            inst.transform.localScale = Vector3.one;
            var parts = new List<CombineInstance>();
            var temps = new List<Mesh>();
            Vector3 rootBone = Vector3.zero;
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
                {
                    var baked = new Mesh();
                    smr.BakeMesh(baked, false);
                    temps.Add(baked);
                    // 뼈대 크기(예: 100배)가 섞여 BakeMesh 결과의 단위가 프리팹마다 다르다 → 회전만 적용한 뒤 렌더러 월드 bounds에 맞춘다
                    var rot = Matrix4x4.Rotate(smr.transform.rotation);
                    var bb = baked.bounds;
                    var rb = new Bounds(rot.MultiplyPoint3x4(bb.center), Vector3.zero);
                    for (int c = 0; c < 8; c++)
                        rb.Encapsulate(rot.MultiplyPoint3x4(bb.center + Vector3.Scale(bb.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1))));
                    float fit = smr.bounds.size.magnitude / Mathf.Max(rb.size.magnitude, 1e-6f);
                    var toWorld = Matrix4x4.Translate(smr.bounds.center) * Matrix4x4.Scale(Vector3.one * fit) * Matrix4x4.Translate(-rb.center) * rot;
                    parts.Add(new CombineInstance { mesh = baked, transform = toWorld });
                    if (smr.rootBone != null) rootBone = smr.rootBone.position;
                }
                else if (r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
                {
                    for (int sub = 0; sub < mf.sharedMesh.subMeshCount; sub++)
                        parts.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = sub, transform = r.transform.localToWorldMatrix });
                }
            }
            // 음수 스케일(거울) 변환은 정점만 뒤집혀 면이 뒤를 보게 되므로 삼각형 순서를 뒤집은 사본을 쓴다
            for (int i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                if (part.transform.determinant >= 0f) continue;
                var flipped = new Mesh { indexFormat = part.mesh.indexFormat };
                flipped.vertices = part.mesh.vertices;
                flipped.normals = part.mesh.normals;
                flipped.uv = part.mesh.uv;
                var t = part.mesh.GetTriangles(part.subMeshIndex);
                for (int k = 0; k < t.Length; k += 3) (t[k + 1], t[k + 2]) = (t[k + 2], t[k + 1]);
                flipped.SetTriangles(t, 0);
                temps.Add(flipped);
                part.mesh = flipped;
                part.subMeshIndex = 0;
                parts[i] = part;
            }
            int vertexCount = parts.Sum(p => p.mesh.vertexCount);
            var mesh = new Mesh { indexFormat = vertexCount > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            Object.DestroyImmediate(inst);
            temps.ForEach(Object.DestroyImmediate);

            mesh.RecalculateBounds();
            var b = mesh.bounds;
            Vector3 pivot = anchor switch
            {
                Anchor.BoundsBottom => new Vector3(b.center.x, b.min.y, b.center.z),
                Anchor.RootBone => rootBone,
                _ => Vector3.zero,
            } + offset;
            var m = Matrix4x4.Rotate(Quaternion.Euler(bakeRot)) * Matrix4x4.Scale(Vector3.one * scale) * Matrix4x4.Translate(-pivot);
            var verts = mesh.vertices;
            var normals = mesh.normals;
            for (int i = 0; i < verts.Length; i++) verts[i] = m.MultiplyPoint3x4(verts[i]);
            for (int i = 0; i < normals.Length; i++) normals[i] = m.MultiplyVector(normals[i]).normalized;
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        static Material DanielMaterial()
        {
            const string path = Root + "/Materials/Accessory_DanielAtlas.mat";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Daniel_Atlas.png");
            if (AssetImporter.GetAtPath(Root + "/Textures/Daniel_Atlas.png") is TextureImporter ti && ti.maxTextureSize != 512)
            {
                ti.maxTextureSize = 512; // 팔레트형 아틀라스라 512로 충분 (원본 2048)
                ti.SaveAndReimport();
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Wonju/CharacterPaint"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        const int IconSize = 128;

        static Texture2D Grab(RenderTexture rt)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = prev;
            return tex;
        }

        static bool IsKey(Color c) => c.r > 0.9f && c.b > 0.9f && c.g < 0.1f;

        /// <summary>자홍색 배경이 아닌 픽셀을 감싸는 화면 영역 (없으면 크기 0).</summary>
        static Rect OpaqueRect(Texture2D tex)
        {
            int minX = tex.width, minY = tex.height, maxX = -1, maxY = -1;
            var pixels = tex.GetPixels();
            for (int y = 0; y < tex.height; y++)
                for (int x = 0; x < tex.width; x++)
                {
                    if (IsKey(pixels[y * tex.width + x])) continue;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            return maxX < 0 ? Rect.zero : Rect.MinMaxRect(minX, minY, maxX + 1, maxY + 1);
        }

        [MenuItem("Tools/Character/Bake Accessory Icons")]
        static void BakeIconsMenu() => Debug.Log(BakeIcons());

        /// <summary>장식마다 3/4 앞모습을 128² PNG로 찍어 Icons/{id}.png(Sprite)로 저장하고 DB icon에 넣습니다. 배경은 자홍색으로 찍어 투명으로 뺍니다.</summary>
        public static string BakeIcons()
        {
            var db = AssetDatabase.LoadAssetAtPath<AccessoryDatabase>(DatabasePath);
            Directory.CreateDirectory(Path.GetFullPath(Root + "/Icons"));
            var key = new Color(1f, 0f, 1f, 1f);
            var preview = new PreviewRenderUtility();
            var rt = new RenderTexture(IconSize * 2, IconSize * 2, 24, RenderTextureFormat.ARGB32);
            int count = 0;
            try
            {
                var cam = preview.camera;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = key;
                cam.fieldOfView = 30f;
                cam.nearClipPlane = 0.01f;
                cam.farClipPlane = 20f;
                cam.targetTexture = rt;
                preview.lights[0].intensity = 1.2f;
                preview.lights[0].transform.rotation = Quaternion.Euler(40f, -30f, 0f);
                preview.ambientColor = new Color(0.45f, 0.45f, 0.45f);

                foreach (var d in db.Items)
                {
                    if (d.prefab == null) continue;
                    var go = preview.InstantiatePrefabInScene(d.prefab);
                    // 손에 드는 장식은 길쭉한 축(y)을 대각선으로, 물총은 옆모습으로 세운다
                    bool handheld = d.DefaultBone.EndsWith("Hand_Socket");
                    go.transform.rotation = !handheld ? Quaternion.identity
                        : d.itemId.StartsWith("water_gun") ? Quaternion.Euler(0f, -90f, 0f) : Quaternion.Euler(0f, 0f, -40f);
                    var b = go.GetComponent<Renderer>().bounds;
                    float radius = b.extents.magnitude;
                    var dir = Quaternion.Euler(15f, 200f, 0f) * Vector3.forward; // 앞쪽 약간 위·옆
                    cam.transform.position = b.center - dir * (radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
                    cam.transform.rotation = Quaternion.LookRotation(dir);
                    cam.Render();
                    var big = Grab(rt);
                    if (OpaqueRect(big).width == 0)
                    {
                        // 미리보기 장면의 첫 렌더가 비어 나올 때가 있다 (첫 장식 모자가 빈 아이콘이 됐음) → 한 번 더
                        Object.DestroyImmediate(big);
                        cam.Render();
                        big = Grab(rt);
                    }

                    // 꼬리·요술봉처럼 가는 장식은 외접구로 맞추면 칸의 일부만 차서 48px 버튼에서 안 보인다.
                    // 찍힌 모양의 화면 영역을 재서 그 중심으로 카메라를 옮기고 다가가 다시 찍는다 (가장 긴 변이 칸의 88%).
                    var opaque = OpaqueRect(big);
                    if (opaque.width > 0)
                    {
                        float depth = Vector3.Dot(b.center - cam.transform.position, cam.transform.forward);
                        var center = cam.ScreenToWorldPoint(new Vector3(opaque.center.x, opaque.center.y, depth));
                        float zoom = Mathf.Clamp(rt.width * 0.88f / Mathf.Max(opaque.width, opaque.height), 1f, 4f);
                        cam.transform.position = center - cam.transform.forward * (depth / zoom);
                        cam.Render();
                        Object.DestroyImmediate(big);
                        big = Grab(rt);
                    }
                    Object.DestroyImmediate(go);

                    // 2×로 찍어 평균으로 줄이고 자홍색 배경은 투명
                    var icon = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
                    for (int y = 0; y < IconSize; y++)
                        for (int x = 0; x < IconSize; x++)
                        {
                            Color sum = Color.clear;
                            float alpha = 0f;
                            for (int k = 0; k < 4; k++)
                            {
                                var c = big.GetPixel(x * 2 + (k & 1), y * 2 + (k >> 1));
                                bool bg = IsKey(c);
                                if (!bg) { sum += c; alpha += 0.25f; }
                            }
                            icon.SetPixel(x, y, alpha > 0f ? new Color(sum.r / (alpha * 4f), sum.g / (alpha * 4f), sum.b / (alpha * 4f), alpha) : Color.clear);
                        }
                    Object.DestroyImmediate(big);
                    var path = $"{Root}/Icons/{d.itemId}.png";
                    File.WriteAllBytes(Path.GetFullPath(path), icon.EncodeToPNG());
                    Object.DestroyImmediate(icon);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    if (AssetImporter.GetAtPath(path) is TextureImporter ti)
                    {
                        ti.textureType = TextureImporterType.Sprite;
                        ti.spriteImportMode = SpriteImportMode.Single;
                        ti.alphaIsTransparency = true;
                        ti.mipmapEnabled = false;
                        ti.maxTextureSize = IconSize;
                        ti.SaveAndReimport();
                    }
                    d.icon = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    count++;
                }
            }
            finally
            {
                preview.camera.targetTexture = null;
                preview.Cleanup();
                rt.Release();
                Object.DestroyImmediate(rt);
            }
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            return $"[AccessoryPlaceholderBuilder] 아이콘 {count}개 → {Root}/Icons";
        }

        [MenuItem("Tools/Character/Export Accessory IDs")]
        static void ExportMenu()
        {
            var db = AssetDatabase.LoadAssetAtPath<AccessoryDatabase>(DatabasePath);
            ApplyPrices(db); // 메쉬를 다시 굽지 않고 가격만 반영할 때도 이 메뉴를 쓴다
            AssetDatabase.SaveAssets();
            ExportItemIds(db);
            Debug.Log($"[AccessoryPlaceholderBuilder] {ItemIdsPath} 갱신");
        }

        // 장식 포인트 가격 (멋질수록 비싸게, 지시서 026). 기본 포인트는 CharacterContract.BasePoints, 스캔은 AccessoryDatabase.ScanPrice.
        static readonly Dictionary<string, int> Prices = new()
        {
            ["glasses_01"] = 10,
            ["hat_01"] = 20, ["backpack_01"] = 20, ["bunny_ears_01"] = 20, ["bear_ears_01"] = 20, ["cat_ears_01"] = 20, ["cat_tail_01"] = 20,
            ["halo_01"] = 30, ["devil_horns_01"] = 30, ["devil_tail_01"] = 30, ["wand_01"] = 30, ["water_gun_01"] = 30,
            ["crown_01"] = 40, ["sword_01"] = 40, ["staff_01"] = 40,
            ["wings_01"] = 50,
        };

        static void ApplyPrices(AccessoryDatabase db)
        {
            foreach (var d in db.Items)
            {
                if (!Prices.TryGetValue(d.itemId, out d.price))
                    Debug.LogError($"[AccessoryPlaceholderBuilder] {d.itemId}: 가격 없음 → 0 (Prices에 추가하세요)");
            }
            EditorUtility.SetDirty(db);
        }

        /// <summary>서버(Server/contract.py)가 같은 목록으로 검사하도록 itemId·본 목록·가격을 내보냅니다.</summary>
        static void ExportItemIds(AccessoryDatabase db)
        {
            var export = new ItemIdExport
            {
                bones = db.AttachableBones.ToArray(),
                items = db.Items.Select(d => new ItemIdExport.Item { itemId = d.itemId, displayName = d.displayName, allowedBones = d.allowedBones, price = d.price }).ToArray(),
                scanPrice = AccessoryDatabase.ScanPrice,
                basePoints = CharacterContract.BasePoints,
            };
            File.WriteAllText(ItemIdsPath, JsonUtility.ToJson(export, true) + "\n", new System.Text.UTF8Encoding(false));
        }

        [System.Serializable]
        class ItemIdExport
        {
            [System.Serializable]
            public class Item
            {
                public string itemId;
                public string displayName;
                public string[] allowedBones;
                public int price;
            }

            public string[] bones;
            public Item[] items;
            public int scanPrice;
            public int basePoints;
        }

        static Material MaterialFor(string name, Color color)
        {
            var path = $"{Root}/Materials/Accessory_{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Wonju/CharacterPaint"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color); // _BaseMap은 셰이더 기본값(흰색)
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
