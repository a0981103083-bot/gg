using System.IO;
using _Project.Scripts.Runtime.Gameplay;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace _Project.Scripts.Editor.Gameplay
{
    /// <summary>
    /// 一鍵生成「Normal 難度滾球收集關卡」。
    /// 選單：Tools / _Project / Build Normal Level (Roll Ball)。
    /// 生成內容：地板、四面邊界牆、玩家球（Rigidbody + BallController）、
    /// 4 顆 PickUp（含 2 顆黃色道具）、6 個障礙物（4 固定 + 2 移動，皆為阻擋/推開，不會即死）、
    /// 攝影機、Directional Light、UI（Score / Win 文字）與 EventSystem。
    /// 需在已儲存或新場景中執行；重複執行會先刪除舊的 Level_Normal 根物件。
    /// </summary>
    public static class LevelSetupTool
    {
        private const string RootName = "Level_Normal";
        private const string MaterialFolder = "Assets/_Project/Art/Materials/Level_Normal";
        private const string LitShaderName = "Universal Render Pipeline/Lit";
        private const string FallbackShaderName = "Standard";

        // 場地：20x20，範圍 x/z ∈ [-10, 10]。球直徑 1，所有空隙 ≥ 3.5。
        private static readonly Vector3 PlayerStart = new Vector3(0f, 0.5f, -8f);

        [MenuItem("Tools/_Project/Build Normal Level (Roll Ball)")]
        public static void BuildLevel()        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning("[LevelSetupTool] 使用者取消，未生成關卡。");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid())
            {
                Debug.LogError("[LevelSetupTool] 沒有有效場景，請先建立或開啟場景。");
                return;
            }

            EnsureTags();

            // 重複執行時移除舊的根物件
            GameObject oldRoot = GameObject.Find(RootName);
            if (oldRoot != null)
            {
                Object.DestroyImmediate(oldRoot);
            }

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Build Normal Level");

            Material floorMat = CreateMaterial("Floor", new Color(0.35f, 0.37f, 0.40f));
            Material wallMat = CreateMaterial("Wall", new Color(0.16f, 0.22f, 0.38f));
            Material obstacleMat = CreateMaterial("Obstacle_Fixed", new Color(0.75f, 0.32f, 0.18f));
            Material obstacleMoverMat = CreateMaterial("Obstacle_Moving", new Color(0.55f, 0.25f, 0.62f));
            Material pickUpMat = CreateMaterial("PickUp_Cyan", new Color(0.15f, 0.85f, 0.95f));
            Material pickUpYellowMat = CreateMaterial("PickUp_Yellow", new Color(0.98f, 0.86f, 0.06f));

            BuildFloorAndWalls(root.transform, floorMat, wallMat);
            GameObject player = BuildPlayer(root.transform);
            BuildPickUps(root.transform, pickUpMat, pickUpYellowMat);
            BuildObstacles(root.transform, obstacleMat, obstacleMoverMat);
            var ui = BuildUi(root.transform);

            // 接上 BallController 的 UI 欄位與勝利音效
            var controller = player.GetComponent<BallController>();
            var so = new SerializedObject(controller);
            so.FindProperty("scoreText").objectReferenceValue = ui.scoreText;
            so.FindProperty("winText").objectReferenceValue = ui.winText;
            so.FindProperty("targetScore").intValue = 4;

            var winClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/WinJingle.wav");
            if (winClip != null)
            {
                so.FindProperty("winClip").objectReferenceValue = winClip;
            }
            else
            {
                Debug.LogWarning("[LevelSetupTool] 找不到 Assets/_Project/Audio/WinJingle.wav，勝利音效未指派（仍可手動拖入 Inspector）。");
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            BuildCameraAndLight(root.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[LevelSetupTool] 關卡生成完成：20x20 場地、4 顆 PickUp、6 個障礙物。請將場景另存新檔（例如 Level_Normal.unity）。", root);
        }

        private static void BuildFloorAndWalls(Transform parent, Material floorMat, Material wallMat)
        {
            // 地板
            CreateBox(parent, "Floor", new Vector3(0f, -0.25f, 0f), new Vector3(20f, 0.5f, 20f), floorMat, withCollider: true);

            // 四面邊界牆（高 2、厚 1，單純阻擋，不掉出場外）
            CreateBox(parent, "Wall_North", new Vector3(0f, 1f, 10f), new Vector3(20f, 2f, 1f), wallMat, true);
            CreateBox(parent, "Wall_South", new Vector3(0f, 1f, -10f), new Vector3(20f, 2f, 1f), wallMat, true);
            CreateBox(parent, "Wall_East", new Vector3(10f, 1f, 0f), new Vector3(1f, 2f, 20f), wallMat, true);
            CreateBox(parent, "Wall_West", new Vector3(-10f, 1f, 0f), new Vector3(1f, 2f, 20f), wallMat, true);
        }

        private static GameObject BuildPlayer(Transform parent)
        {
            var player = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            player.name = "Player";
            player.tag = "Player";
            player.transform.SetParent(parent);
            player.transform.position = PlayerStart;
            player.GetComponent<Renderer>().sharedMaterial = CreateMaterial("Player", new Color(0.28f, 0.55f, 0.95f));

            var rb = player.AddComponent<Rigidbody>();
            rb.mass = 1f;
            rb.linearDamping = 0.5f;   // Unity 6：linearDamping（舊版名 drag）
            rb.angularDamping = 0.05f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            player.AddComponent<AudioSource>().playOnAwake = false;
            player.AddComponent<BallController>();

            return player;
        }

        private static void BuildPickUps(Transform parent, Material cyanMat, Material yellowMat)
        {
            // 4 顆 PickUp：位置刻意繞行（中央線後方、左後、右前、左前）
            CreatePickUp(parent, "PickUp_01_Center", new Vector3(0f, 0.75f, 6f), cyanMat);
            CreatePickUp(parent, "PickUp_02_Yellow_BackLeft", new Vector3(-7f, 0.75f, -6f), yellowMat);
            CreatePickUp(parent, "PickUp_03_Right", new Vector3(7f, 0.75f, 7f), cyanMat);
            CreatePickUp(parent, "PickUp_04_Yellow_FrontLeft", new Vector3(-6f, 0.75f, 6.5f), yellowMat);
        }

        private static void CreatePickUp(Transform parent, string name, Vector3 position, Material mat)
        {
            var pickup = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pickup.name = name;
            pickup.tag = "PickUp";
            pickup.transform.SetParent(parent);
            pickup.transform.position = position;
            pickup.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);

            var col = pickup.GetComponent<Collider>();
            col.isTrigger = true;

            pickup.GetComponent<Renderer>().sharedMaterial = mat;
            pickup.AddComponent<Pickup>();
        }

        private static void BuildObstacles(Transform parent, Material fixedMat, Material moverMat)
        {
            // ---------- 固定障礙物（4 個）----------
            // 中央橫牆：兩側各留約 5.5 單位通道（球直徑 1 的 5 倍以上）
            CreateBox(parent, "Obstacle_Wall_Center", new Vector3(0f, 1f, 0f), new Vector3(8f, 2f, 1f), fixedMat, true);

            // 左前柱，與中央牆、西牆之間留出繞行路線
            CreateBox(parent, "Obstacle_Pillar_A", new Vector3(-5f, 1f, -3.5f), new Vector3(2f, 2f, 2f), fixedMat, true);

            // 右後柱，逼玩家斜向繞行至 PickUp_03
            CreateBox(parent, "Obstacle_Pillar_B", new Vector3(5f, 1f, 3.5f), new Vector3(2f, 2f, 2f), fixedMat, true);

            // 右側縱牆：上下各留通道
            CreateBox(parent, "Obstacle_Wall_Right", new Vector3(7.5f, 1f, -2f), new Vector3(1f, 2f, 6f), fixedMat, true);

            // ---------- 移動障礙物（2 個，慢速來回，推開不即死）----------
            // Mover_1：在 z=4.5 的線上沿 X 來回，掃 x ∈ [-3, 3]，兩側各留 >6 通道
            CreateMover(parent, "Obstacle_Mover_1", new Vector3(-3f, 1f, 4.5f), new Vector3(2f, 2f, 2f),
                moverMat, Vector3.right, 6f, 2f);

            // Mover_2：在 z=-4.5 的線上沿 X 來回，掃 x ∈ [-2.5, 2.5]，速率更慢
            CreateMover(parent, "Obstacle_Mover_2", new Vector3(-2.5f, 1f, -4.5f), new Vector3(2f, 2f, 2f),
                moverMat, Vector3.right, 5f, 1.5f);
        }

        private static void CreateMover(Transform parent, string name, Vector3 position, Vector3 size,
            Material mat, Vector3 axis, float distance, float speed)
        {
            var go = CreateBox(parent, name, position, size, mat, withCollider: true);

            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            var mover = go.AddComponent<ObstacleMover>();
            var so = new SerializedObject(mover);
            so.FindProperty("moveAxis").vector3Value = axis;
            so.FindProperty("distance").floatValue = distance;
            so.FindProperty("speed").floatValue = speed;
            so.FindProperty("pauseAtEnds").floatValue = 0.4f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 position, Vector3 size,
            Material mat, bool withCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = position;
            go.transform.localScale = size;

            if (!withCollider)
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }

            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static (TextMeshProUGUI scoreText, TextMeshProUGUI winText) BuildUi(Transform parent)
        {
            var uiRoot = new GameObject("UI");
            uiRoot.transform.SetParent(parent);

            var canvas = uiRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = uiRoot.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            uiRoot.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            var scoreText = CreateText(canvas.transform, "ScoreText", new Vector2(40f, -40f),
                TextAlignmentOptions.TopLeft, 64, new Color(0.9f, 0.9f, 0.9f));
            SetAnchors(scoreText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f));

            var winText = CreateText(canvas.transform, "WinText", Vector2.zero,
                TextAlignmentOptions.Center, 96, new Color(0.2f, 0.9f, 0.3f));
            winText.rectTransform.sizeDelta = new Vector2(1200f, 200f);

            // EventSystem：依專案規範使用 InputSystemUIInputModule（Input System only）
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(parent);
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            return (scoreText, winText);
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, Vector2 anchoredPos,
            TextAlignmentOptions alignment, int fontSize, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = new Vector2(600f, 100f);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.text = string.Empty;
            return tmp;
        }

        private static void SetAnchors(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = anchorMin;
        }

        private static void BuildCameraAndLight(Transform parent)
        {
            if (Camera.main == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.transform.SetParent(parent);
                camGo.tag = "MainCamera";
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.08f, 0.10f, 0.15f);
                cam.fieldOfView = 55f;
                camGo.transform.position = new Vector3(0f, 17f, -13f);
                camGo.transform.rotation = Quaternion.Euler(52f, 0f, 0f);
                camGo.AddComponent<AudioListener>();
            }

            if (Object.FindFirstObjectByType<Light>() == null)
            {
                var lightGo = new GameObject("Directional Light");
                lightGo.transform.SetParent(parent);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.1f;
                light.shadows = LightShadows.Soft;
                lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }
        }

        private static Material CreateMaterial(string name, Color baseColor)
        {
            if (!Directory.Exists(MaterialFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Art/Materials", "Level_Normal");
            }

            string path = $"{MaterialFolder}/{name}.mat";
            var shader = Shader.Find(LitShaderName);
            if (shader == null)
            {
                shader = Shader.Find(FallbackShaderName);
            }

            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", baseColor);
            }
            else if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", baseColor);
            }

            AssetDatabase.CreateAsset(mat, AssetDatabase.GenerateUniqueAssetPath(path));
            return mat;
        }

        private static void EnsureTags()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var tagsProp = tagManager.FindProperty("tags");

            foreach (var tag in new[] { "Player", "PickUp" })
            {
                if (TagExists(tagsProp, tag))
                {
                    continue;
                }

                tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
                tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
            }

            tagManager.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        private static bool TagExists(SerializedProperty tagsProp, string tag)
        {
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
