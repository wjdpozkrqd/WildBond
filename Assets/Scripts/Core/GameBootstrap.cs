using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using WildBond.Player;

namespace WildBond.Core
{
    /// <summary>
    /// Builds the whole 0.1.0 prototype world at runtime: forest ground, trees, rocks,
    /// the player, the follow camera and the touch HUD. No hand-made scene content,
    /// so the project stays buildable from source alone.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        private static bool built;

        // Startup log: written to a file and shown on screen for a few seconds,
        // so a black screen can still be diagnosed from the phone afterwards.
        // File: <persistentDataPath>/boot.log
        // (Android/data/com.wildbond.game/files/boot.log, readable with MT Manager).
        private static readonly List<string> bootLines = new List<string>();
        private static readonly Dictionary<string, int> seenErrors = new Dictionary<string, int>();
        private static Material litAnchor;

        private static string BootLogPath
        {
            get
            {
                try { return Path.Combine(Application.persistentDataPath, "boot.log"); }
                catch { return null; }
            }
        }

        private static void BootLog(string message)
        {
            string line = "[" + Time.realtimeSinceStartup.ToString("F2") + "s] " + message;
            bootLines.Add(line);
            Debug.Log("[Boot] " + message);
            try
            {
                string path = BootLogPath;
                if (path != null) File.AppendAllText(path, line + "\n");
            }
            catch { /* logging must never break startup */ }
        }

        private void Awake()
        {
            if (built) return;
            built = true;

            // Fresh log each launch, so one run never appends to the last.
            try
            {
                string path = BootLogPath;
                if (path != null && File.Exists(path)) File.Delete(path);
            }
            catch { /* logging must never break startup */ }

            Application.logMessageReceived += (condition, stackTrace, type) =>
            {
                if (type != LogType.Error && type != LogType.Exception) return;
                if (!seenErrors.TryGetValue(condition, out int count)) count = 0;
                seenErrors[condition] = count + 1;
                if (count >= 5) return; // same error every frame: log it 5 times, then stop
                string trace = "";
                if (!string.IsNullOrEmpty(stackTrace))
                {
                    string[] traceLines = stackTrace.Split('\n');
                    int take = Math.Min(3, traceLines.Length);
                    string[] first = new string[take];
                    for (int i = 0; i < take; i++) first[i] = traceLines[i].Trim();
                    trace = " | " + string.Join(" <- ", first);
                }
                BootLog("UNITY " + type + ": " + condition + trace);
            };

            BootLog("Awake start, device: " + SystemInfo.deviceModel +
                ", gpu: " + SystemInfo.graphicsDeviceName +
                ", api: " + SystemInfo.graphicsDeviceType);
            BootLog("URP/Lit shader present: " +
                (Shader.Find("Universal Render Pipeline/Lit") != null));
            BootLog("builtin font present: " +
                (Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") != null));
            try
            {
                CreateSun(); BootLog("sun ok");
                CreateGround(); BootLog("ground ok");
                CreateForest(); BootLog("forest ok");
                Transform player = CreatePlayer(); BootLog("player ok");
                Transform cameraRig = CreateCamera(player); BootLog("camera ok");
                player.GetComponent<PlayerController>().cameraYawSource = cameraRig;
                CreateHud(); BootLog("hud ok");
                ShowBootLog();
                BootLog("Awake done, first frame should follow");
            }
            catch (Exception e)
            {
                BootLog("AWAKE FAILED: " + e.GetType().Name + ": " + e.Message);
                ShowFatalError(e.ToString());
            }
        }

        /// <summary>Last-resort visible error: own camera + full-screen text, so a
        /// startup failure shows words instead of a black screen.</summary>
        private static void ShowFatalError(string message)
        {
            try
            {
                if (UnityEngine.Camera.main == null)
                {
                    GameObject cameraObject = new GameObject("ErrorCamera");
                    UnityEngine.Camera camera = cameraObject.AddComponent<UnityEngine.Camera>();
                    camera.clearFlags = CameraClearFlags.SolidColor;
                    camera.backgroundColor = Color.black;
                }

                GameObject canvasObject = new GameObject("ErrorCanvas");
                Canvas canvas = canvasObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                string shown = message.Length > 600 ? message.Substring(0, 600) : message;
                Text text = MakeText(canvasObject.transform, font,
                    "启动失败，请把这屏发给 MC:\n" + shown, 20, TextAnchor.UpperLeft);
                text.color = new Color(1f, 0.4f, 0.4f);
                RectTransform rect = text.rectTransform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.pivot = new Vector2(0f, 1f);
                rect.offsetMin = new Vector2(16f, 16f);
                rect.offsetMax = new Vector2(-16f, -16f);
            }
            catch { /* nothing left to try */ }
        }

        /// <summary>Small boot log overlay, bottom-left, gone after 12 seconds.</summary>
        private static void ShowBootLog()
        {
            try
            {
                GameObject canvasObject = new GameObject("BootLog");
                Canvas canvas = canvasObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                int start = Math.Max(0, bootLines.Count - 8);
                Text text = MakeText(canvasObject.transform, font,
                    string.Join("\n", bootLines.GetRange(start, bootLines.Count - start)),
                    15, TextAnchor.LowerLeft);
                text.color = new Color(1f, 1f, 1f, 0.75f);
                RectTransform rect = text.rectTransform;
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(1f, 0f);
                rect.pivot = new Vector2(0f, 0f);
                rect.anchoredPosition = new Vector2(10f, 10f);
                rect.sizeDelta = new Vector2(0f, 180f);
                UnityEngine.Object.Destroy(canvasObject, 12f);
            }
            catch { /* boot log display is optional */ }
        }

        private static Material Mat(Color color)
        {
            // Anchor materials are created at build time under Resources/WildBondAnchor
            // so their shaders are guaranteed in the player build. Clone so each
            // caller gets its own color.
            if (litAnchor == null)
                litAnchor = Resources.Load<Material>("WildBondAnchor/Lit");
            if (litAnchor != null)
            {
                Material material = UnityEngine.Object.Instantiate(litAnchor);
                material.color = color;
                return material;
            }
            // Fallback: runtime lookup (only works if the shader survived stripping).
            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard")
                ?? Shader.Find("Unlit/Color");
            if (shader == null)
                throw new InvalidOperationException("no usable shader found for materials");
            Material fallback = new Material(shader);
            fallback.color = color;
            return fallback;
        }

        private static void CreateSun()
        {
            GameObject sun = new GameObject("Sun");
            Light light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
        }

        private static void CreateGround()
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(22f, 1f, 22f);
            ground.GetComponent<Renderer>().material = Mat(new Color(0.32f, 0.52f, 0.28f));
        }

        private static void CreateForest()
        {
            GameObject forest = new GameObject("Forest");
            Material trunkMaterial = Mat(new Color(0.40f, 0.28f, 0.18f));
            Material rockMaterial = Mat(new Color(0.45f, 0.45f, 0.47f));
            System.Random random = new System.Random(20261209);

            for (int i = 0; i < 80; i++)
            {
                Vector3 position = RandomPoint(random, 10f, 100f);
                GameObject tree = new GameObject("Tree");
                tree.transform.SetParent(forest.transform);
                tree.transform.position = position;

                GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.transform.SetParent(tree.transform);
                trunk.transform.localPosition = new Vector3(0f, 1.4f, 0f);
                trunk.transform.localScale = new Vector3(0.35f, 1.4f, 0.35f);
                trunk.GetComponent<Renderer>().material = trunkMaterial;

                float green = 0.40f + (float)random.NextDouble() * 0.15f;
                Material leafMaterial = Mat(new Color(0.16f, green, 0.20f));

                GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crown.transform.SetParent(tree.transform);
                crown.transform.localPosition = new Vector3(0f, 3.6f, 0f);
                float crownSize = 2.2f + (float)random.NextDouble() * 1.1f;
                crown.transform.localScale = Vector3.one * crownSize;
                crown.GetComponent<Renderer>().material = leafMaterial;
                UnityEngine.Object.Destroy(crown.GetComponent<Collider>());

                GameObject top = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                top.transform.SetParent(tree.transform);
                top.transform.localPosition = new Vector3(0.4f, 4.8f, 0.2f);
                top.transform.localScale = Vector3.one * (crownSize * 0.6f);
                top.GetComponent<Renderer>().material = leafMaterial;
                UnityEngine.Object.Destroy(top.GetComponent<Collider>());
            }

            for (int i = 0; i < 16; i++)
            {
                GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                rock.name = "Rock";
                rock.transform.SetParent(forest.transform);
                rock.transform.position = RandomPoint(random, 8f, 95f);
                rock.transform.localScale = new Vector3(
                    1f + (float)random.NextDouble() * 1.6f,
                    0.7f + (float)random.NextDouble() * 0.7f,
                    1f + (float)random.NextDouble() * 1.6f);
                rock.transform.position += Vector3.up * rock.transform.localScale.y * 0.3f;
                rock.GetComponent<Renderer>().material = rockMaterial;
            }

            for (int i = 0; i < 24; i++)
            {
                GameObject bush = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bush.name = "Bush";
                bush.transform.SetParent(forest.transform);
                bush.transform.position = RandomPoint(random, 6f, 100f) + Vector3.up * 0.4f;
                bush.transform.localScale = Vector3.one * (0.8f + (float)random.NextDouble() * 0.8f);
                bush.GetComponent<Renderer>().material = Mat(new Color(0.22f, 0.45f, 0.22f));
                UnityEngine.Object.Destroy(bush.GetComponent<Collider>());
            }
        }

        private static Vector3 RandomPoint(System.Random random, float minRadius, float maxRadius)
        {
            double angle = random.NextDouble() * System.Math.PI * 2.0;
            double radius = minRadius + random.NextDouble() * (maxRadius - minRadius);
            return new Vector3((float)(System.Math.Cos(angle) * radius), 0f, (float)(System.Math.Sin(angle) * radius));
        }

        private static Transform CreatePlayer()
        {
            GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            UnityEngine.Object.Destroy(player.GetComponent<Collider>());
            player.GetComponent<Renderer>().material = Mat(new Color(0.20f, 0.45f, 0.90f));
            player.transform.position = new Vector3(0f, 1.05f, 0f);

            CharacterController controller = player.AddComponent<CharacterController>();
            controller.height = 1.9f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.05f, 0f);

            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(player.transform);
            head.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            head.transform.localScale = Vector3.one * 0.45f;
            head.GetComponent<Renderer>().material = Mat(new Color(0.95f, 0.80f, 0.65f));
            UnityEngine.Object.Destroy(head.GetComponent<Collider>());

            player.AddComponent<PlayerController>();
            return player.transform;
        }

        private static Transform CreateCamera(Transform player)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            UnityEngine.Camera camera = cameraObject.AddComponent<UnityEngine.Camera>();
            camera.fieldOfView = 60f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 320f;
            cameraObject.AddComponent<AudioListener>();

            WildBond.Camera.ThirdPersonCamera follow = cameraObject.AddComponent<WildBond.Camera.ThirdPersonCamera>();
            follow.target = player;
            return cameraObject.transform;
        }

        private static void CreateHud()
        {
            GameObject canvasObject = new GameObject("HUD");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            canvasObject.AddComponent<GraphicRaycaster>();

            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            Text title = MakeText(canvasObject.transform, font, "WildBond 0.1.0", 30, TextAnchor.UpperLeft);
            RectTransform titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(0f, 1f);
            titleRect.pivot = new Vector2(0f, 1f);
            titleRect.anchoredPosition = new Vector2(18f, -14f);
            titleRect.sizeDelta = new Vector2(500f, 44f);

            Text hint = MakeText(canvasObject.transform, font, "左摇杆移动（推满奔跑） · 右按钮跳跃 · 拖动右半屏转镜头", 17, TextAnchor.UpperCenter);
            hint.color = new Color(1f, 1f, 1f, 0.85f);
            RectTransform hintRect = hint.rectTransform;
            hintRect.anchorMin = new Vector2(0.5f, 1f);
            hintRect.anchorMax = new Vector2(0.5f, 1f);
            hintRect.pivot = new Vector2(0.5f, 1f);
            hintRect.anchoredPosition = new Vector2(0f, -16f);
            hintRect.sizeDelta = new Vector2(760f, 30f);

            // Joystick, bottom-left.
            GameObject joystickBase = MakeCircle(canvasObject.transform, new Vector2(120f, 120f), 190f, new Color(1f, 1f, 1f, 0.20f));
            GameObject knob = MakeCircle(joystickBase.transform, Vector2.zero, 78f, new Color(1f, 1f, 1f, 0.45f));
            RectTransform knobRect = (RectTransform)knob.transform;
            knobRect.anchorMin = new Vector2(0.5f, 0.5f);
            knobRect.anchorMax = new Vector2(0.5f, 0.5f);
            knobRect.anchoredPosition = Vector2.zero;
            VirtualJoystick joystick = joystickBase.AddComponent<VirtualJoystick>();
            joystick.knob = (RectTransform)knob.transform;
            joystick.radius = 55f;

            // Jump button, bottom-right.
            GameObject jumpButton = MakeCircle(canvasObject.transform, new Vector2(-120f, 120f), 104f, new Color(1f, 1f, 1f, 0.28f));
            RectTransform jumpRect = (RectTransform)jumpButton.transform;
            jumpRect.anchorMin = new Vector2(1f, 0f);
            jumpRect.anchorMax = new Vector2(1f, 0f);
            jumpRect.pivot = new Vector2(0.5f, 0.5f);
            jumpButton.AddComponent<VirtualJumpButton>();
            Text jumpLabel = MakeText(jumpButton.transform, font, "跳", 34, TextAnchor.MiddleCenter);
            jumpLabel.rectTransform.anchorMin = Vector2.zero;
            jumpLabel.rectTransform.anchorMax = Vector2.one;
            jumpLabel.rectTransform.offsetMin = Vector2.zero;
            jumpLabel.rectTransform.offsetMax = Vector2.zero;
        }

        private static Text MakeText(Transform parent, Font font, string content, int size, TextAnchor anchor)
        {
            GameObject textObject = new GameObject("Text");
            textObject.transform.SetParent(parent, false);
            Text text = textObject.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = Color.white;
            return text;
        }

        private static GameObject MakeCircle(Transform parent, Vector2 anchoredPosition, float size, Color color)
        {
            GameObject circle = new GameObject("Circle");
            circle.transform.SetParent(parent, false);
            Image image = circle.AddComponent<Image>();
            image.color = color;
            RectTransform rect = (RectTransform)circle.transform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = new Vector2(size, size);
            return circle;
        }
    }
}
