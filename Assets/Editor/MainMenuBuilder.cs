using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace OsuLowBudget.Editor
{
    /// <summary>
    /// Editor utility to scaffold the Main Menu UI hierarchy and configure Sprite Swap buttons.
    /// </summary>
    public static class MainMenuBuilder
    {
        private const string MenuSpritesFolder = "Assets/Sprites/UI/Menu";
        private const string ModernButtonHoverTypeName = "ModernButtonHover";

        private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        private static readonly Vector2 ButtonSize = new Vector2(420f, 85f);
        private const float ButtonSpacing = 20f;
        private const float PanelLeftMargin = 80f;

        private readonly struct MenuButtonSpec
        {
            public readonly string GameObjectName;
            public readonly string SpritePrefix;

            public MenuButtonSpec(string gameObjectName, string spritePrefix)
            {
                GameObjectName = gameObjectName;
                SpritePrefix = spritePrefix;
            }
        }

        private static readonly MenuButtonSpec[] ButtonSpecs =
        {
            new MenuButtonSpec("PlayButton", "button-play"),
            new MenuButtonSpec("SelectSongButton", "button-select-song"),
            new MenuButtonSpec("OptionsButton", "button-settings"),
            new MenuButtonSpec("ExitButton", "button-exit")
        };

        [MenuItem("Tools/Build Main Menu")]
        public static void BuildMainMenu()
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Build Main Menu");
            int undoGroup = Undo.GetCurrentGroup();

            Canvas canvas = FindOrCreateCanvas();
            EnsureEventSystem();

            GameObject panel = CreateMainMenuPanel(canvas.transform);
            Type modernButtonHoverType = FindMonoBehaviourType(ModernButtonHoverTypeName);

            foreach (MenuButtonSpec spec in ButtonSpecs)
            {
                CreateMenuButton(panel.transform, spec, modernButtonHoverType);
            }

            if (modernButtonHoverType == null)
            {
                Debug.LogWarning(
                    $"[MainMenuBuilder] Komponen '{ModernButtonHoverTypeName}' belum ditemukan di project. " +
                    "Tombol tetap dibuat, namun komponen tersebut belum dipasang.");
            }

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Selection.activeGameObject = panel;
            Undo.CollapseUndoOperations(undoGroup);

            Debug.Log("[MainMenuBuilder] Main Menu berhasil dibuat.");
        }

        private static Canvas FindOrCreateCanvas()
        {
            Canvas canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasObj = new GameObject(
                    "Canvas",
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasScaler),
                    typeof(GraphicRaycaster));
                Undo.RegisterCreatedObjectUndo(canvasObj, "Create Main Menu Canvas");

                canvas = canvasObj.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = Undo.AddComponent<CanvasScaler>(canvas.gameObject);
            }
            else
            {
                Undo.RecordObject(scaler, "Configure CanvasScaler");
            }

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (canvas.GetComponent<GraphicRaycaster>() == null)
            {
                Undo.AddComponent<GraphicRaycaster>(canvas.gameObject);
            }

            return canvas;
        }

        private static void EnsureEventSystem()
        {
            EventSystem existing = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            if (existing != null)
            {
                return;
            }

            GameObject eventSystemObj = new GameObject("EventSystem", typeof(EventSystem));
            Undo.RegisterCreatedObjectUndo(eventSystemObj, "Create EventSystem");

#if ENABLE_INPUT_SYSTEM
            Undo.AddComponent<InputSystemUIInputModule>(eventSystemObj);
#else
            Undo.AddComponent<StandaloneInputModule>(eventSystemObj);
#endif
        }

        private static GameObject CreateMainMenuPanel(Transform canvasTransform)
        {
            Transform existingPanel = canvasTransform.Find("MainMenuPanel");
            if (existingPanel != null)
            {
                Undo.DestroyObjectImmediate(existingPanel.gameObject);
            }

            GameObject panelObj = new GameObject(
                "MainMenuPanel",
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            Undo.RegisterCreatedObjectUndo(panelObj, "Create MainMenuPanel");
            Undo.SetTransformParent(panelObj.transform, canvasTransform, "Parent MainMenuPanel");

            RectTransform rect = panelObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(PanelLeftMargin, 0f);
            rect.localScale = Vector3.one;

            VerticalLayoutGroup layout = panelObj.GetComponent<VerticalLayoutGroup>();
            layout.spacing = ButtonSpacing;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            ContentSizeFitter fitter = panelObj.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            return panelObj;
        }

        private static void CreateMenuButton(Transform parent, MenuButtonSpec spec, Type modernButtonHoverType)
        {
            GameObject buttonObj = new GameObject(
                spec.GameObjectName,
                typeof(RectTransform),
                typeof(Image),
                typeof(Button));
            Undo.RegisterCreatedObjectUndo(buttonObj, $"Create {spec.GameObjectName}");
            Undo.SetTransformParent(buttonObj.transform, parent, $"Parent {spec.GameObjectName}");

            RectTransform rect = buttonObj.GetComponent<RectTransform>();
            rect.sizeDelta = ButtonSize;
            rect.localScale = Vector3.one;

            Sprite defaultSprite = LoadMenuSprite(spec.SpritePrefix, "default");
            Sprite hoverSprite = LoadMenuSprite(spec.SpritePrefix, "hover");
            Sprite pressedSprite = LoadMenuSprite(spec.SpritePrefix, "pressed");
            Sprite disabledSprite = LoadMenuSprite(spec.SpritePrefix, "disabled");

            Image image = buttonObj.GetComponent<Image>();
            image.sprite = defaultSprite;
            image.raycastTarget = true;

            Button button = buttonObj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = hoverSprite,
                pressedSprite = pressedSprite,
                selectedSprite = hoverSprite,
                disabledSprite = disabledSprite
            };

            if (modernButtonHoverType != null)
            {
                Undo.AddComponent(buttonObj, modernButtonHoverType);
            }
        }

        private static Sprite LoadMenuSprite(string prefix, string state)
        {
            string assetPath = $"{MenuSpritesFolder}/{prefix}-{state}.png";

            // Supports both Single and Multiple sprite import modes.
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite != null)
            {
                return sprite;
            }

            sprite = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().FirstOrDefault();
            if (sprite == null)
            {
                Debug.LogWarning($"[MainMenuBuilder] Sprite tidak ditemukan pada path: {assetPath}");
            }

            return sprite;
        }

        private static Type FindMonoBehaviourType(string typeName)
        {
            return TypeCache.GetTypesDerivedFrom<MonoBehaviour>()
                .FirstOrDefault(t => !t.IsAbstract && string.Equals(t.Name, typeName, StringComparison.Ordinal));
        }
    }
}
