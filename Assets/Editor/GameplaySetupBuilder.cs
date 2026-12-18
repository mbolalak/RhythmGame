using System.IO;
using OsuLowBudget.Gameplay;
using OsuLowBudget.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#else
using UnityEngine.EventSystems;
#endif

namespace OsuLowBudget.Editor
{
    /// <summary>
    /// Editor utility untuk membuat sprite prosedural, prefab gameplay, GameManager, HUDPanel, ResultPanel, dan wiring UI.
    /// </summary>
    public static class GameplaySetupBuilder
    {
        private const string GeneratedSpritesFolder = "Assets/Sprites/Generated";
        private const string PrefabsFolder = "Assets/Prefabs";
        private const string MaterialsFolder = "Assets/Materials";

        private const string CircleSpritePath = GeneratedSpritesFolder + "/CircleSprite.png";
        private const string RingSpritePath = GeneratedSpritesFolder + "/RingSprite.png";
        private const string SliderMaterialPath = MaterialsFolder + "/SliderLineMaterial.mat";
        private const string TargetCirclePrefabPath = PrefabsFolder + "/TargetCirclePrefab.prefab";
        private const string SliderObjectPrefabPath = PrefabsFolder + "/SliderObjectPrefab.prefab";
        private const string SpinnerObjectPrefabPath = PrefabsFolder + "/SpinnerObjectPrefab.prefab";
        private const string JudgmentPopupPrefabPath = PrefabsFolder + "/JudgmentPopupPrefab.prefab";

        private const string HudSpritesFolder = "Assets/Sprites/UI/HUD";
        private const string PerfectSpritePath = HudSpritesFolder + "/icon-judgment-perfect-hud.png";
        private const string GreatSpritePath = HudSpritesFolder + "/icon-judgment-great-hud.png";
        private const string GoodSpritePath = HudSpritesFolder + "/icon-judgment-good-hud.png";
        private const string MissSpritePath = HudSpritesFolder + "/icon-judgment-miss-hud.png";

        private const string SkinSpritesFolder = "Assets/Sprites/Skin";
        private const string SkinHitCirclePath = SkinSpritesFolder + "/hitcircle.png";
        private const string SkinHitCircleOverlayPath = SkinSpritesFolder + "/hitcircleoverlay.png";
        private const string SkinApproachPath = SkinSpritesFolder + "/approachcircle.png";
        private const string SkinReverseArrowPath = SkinSpritesFolder + "/reversearrow.png";
        private const string SkinSliderBallPath = SkinSpritesFolder + "/sliderb0.png";
        private const string SkinSliderFollowCirclePath = SkinSpritesFolder + "/sliderfollowcircle.png";
        private const string SkinSpinnerCirclePath = SkinSpritesFolder + "/spinner-circle.png";
        private const string SkinDefaultBgPath = SkinSpritesFolder + "/menu-background.jpg";

        private const string SkinUiFolder = SkinSpritesFolder + "/UI";
        private const string SkinRankingPanelPath = SkinUiFolder + "/ranking-panel.png";
        private const string SkinRankingXPath = SkinUiFolder + "/ranking-X.png";
        private const string SkinRankingSPath = SkinUiFolder + "/ranking-S.png";
        private const string SkinRankingAPath = SkinUiFolder + "/ranking-A.png";
        private const string SkinRankingBPath = SkinUiFolder + "/ranking-B.png";
        private const string SkinRankingCPath = SkinUiFolder + "/ranking-C.png";
        private const string SkinRankingDPath = SkinUiFolder + "/ranking-D.png";
        private const string SkinRankingPerfectPath = SkinUiFolder + "/ranking-perfect.png";
        private const string SkinRankingRetryPath = SkinUiFolder + "/ranking-retry.png";
        private const string SkinPauseOverlayPath = SkinUiFolder + "/pause-overlay.png";
        private const string SkinFailBackgroundPath = SkinUiFolder + "/fail-background.png";
        private const string SkinMenuSnowPath = SkinUiFolder + "/menu-snow.png";
        private const string SkinCount3Path = SkinUiFolder + "/count3.png";
        private const string SkinCount2Path = SkinUiFolder + "/count2.png";
        private const string SkinCount1Path = SkinUiFolder + "/count1.png";
        private const string SkinGoPath = SkinUiFolder + "/go.png";
        private const string SkinHit300Path = SkinUiFolder + "/hit300.png";
        private const string SkinHit100Path = SkinUiFolder + "/hit100.png";
        private const string SkinHit50Path = SkinUiFolder + "/hit50.png";
        private const string SkinHit0Path = SkinUiFolder + "/hit0.png";
        private const string SkinSongSelectTopPath = SkinUiFolder + "/songselect-top.png";
        private const string SkinSongSelectBottomPath = SkinUiFolder + "/songselect-bottom.png";
        private const string SkinSongCardBgPath = SkinUiFolder + "/menu-button-background.png";

        private const string SkinAudioFolder = "Assets/Audio/Skin";
        private const string SkinHitNormalPath = SkinAudioFolder + "/normal-hitnormal.wav";
        private const string SkinHitWhistlePath = SkinAudioFolder + "/normal-hitwhistle.wav";
        private const string SkinHitFinishPath = SkinAudioFolder + "/normal-hitfinish.wav";
        private const string SkinHitClapPath = SkinAudioFolder + "/normal-hitclap.wav";
        private const string SkinComboBreakPath = SkinAudioFolder + "/combobreak.wav";
        private const string SkinUiHoverPath = SkinAudioFolder + "/menuclick.mp3";
        private const string SkinUiClickPath = SkinAudioFolder + "/click-short-confirm.wav";
        private const string SkinWelcomePath = SkinAudioFolder + "/welcome.wav";
        private const string SkinFailSoundPath = SkinAudioFolder + "/failsound.wav";
        private const string SkinApplausePath = SkinAudioFolder + "/applause.wav";
        private const string SkinPauseHoverPath = SkinAudioFolder + "/pause-hover.mp3";
        private const string SkinPauseContinueClickPath = SkinAudioFolder + "/pause-continue-click.wav";
        private const string SkinPauseRetryClickPath = SkinAudioFolder + "/pause-retry-click.wav";
        private const string SkinPauseBackClickPath = SkinAudioFolder + "/pause-back-click.wav";
        private const string SkinCount3AudioPath = SkinAudioFolder + "/count3s.wav";
        private const string SkinCount2AudioPath = SkinAudioFolder + "/count2s.wav";
        private const string SkinCount1AudioPath = SkinAudioFolder + "/count1s.wav";
        private const string SkinGoAudioPath = SkinAudioFolder + "/gos.wav";
        private const string SkinSelectDifficultyPath = SkinAudioFolder + "/select-difficulty.wav";
        private const string SkinMenuBackPath = SkinAudioFolder + "/menuback.wav";
        private const string SkinSeeyaPath = SkinAudioFolder + "/seeya.wav";

        private const string OsuSpritesFolder = "Assets/Sprites/OsuResources";
        private const string OsuDiscSpritePath = OsuSpritesFolder + "/Gameplay/disc.png";
        private const string OsuApproachSpritePath = OsuSpritesFolder + "/Gameplay/approachcircle.png";
        private const string OsuRingGlowSpritePath = OsuSpritesFolder + "/Gameplay/ring-glow.png";
        private const string OsuReverseArrowSpritePath = OsuSpritesFolder + "/Gameplay/repeat-edge-piece.png";
        private const string OsuSpinnerGlowSpritePath = OsuSpritesFolder + "/Gameplay/spinner-glow.png";
        private const string OsuCursorSpritePath = OsuSpritesFolder + "/Cursor/menu-cursor.png";
        private const string OsuCursorTrailPath = OsuSpritesFolder + "/Cursor/cursortrail.png";
        private const string OsuDefaultBgPath = OsuSpritesFolder + "/Backgrounds/menu-background-1.jpg";

        private const string OsuAudioGameplayFolder = "Assets/Audio/OsuResources/Gameplay";
        private const string OsuAudioUiFolder = "Assets/Audio/OsuResources/UI";
        private const string OsuHitNormalPath = OsuAudioGameplayFolder + "/normal-hitnormal.wav";
        private const string OsuHitWhistlePath = OsuAudioGameplayFolder + "/normal-hitwhistle.wav";
        private const string OsuHitFinishPath = OsuAudioGameplayFolder + "/normal-hitfinish.wav";
        private const string OsuHitClapPath = OsuAudioGameplayFolder + "/normal-hitclap.wav";
        private const string OsuSliderTickPath = OsuAudioGameplayFolder + "/normal-slidertick.wav";
        private const string OsuComboBreakPath = OsuAudioGameplayFolder + "/combobreak.wav";
        private const string OsuUiHoverPath = OsuAudioUiFolder + "/button-hover.wav";
        private const string OsuUiClickPath = OsuAudioUiFolder + "/button-select.wav";

        private const int ProceduralTextureSize = 256;
        private const float ProceduralPixelsPerUnit = 256f;

        [MenuItem("Tools/Setup Gameplay & Prefabs")]
        public static void SetupGameplayAndPrefabs()
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Setup Gameplay & Prefabs");
            int undoGroup = Undo.GetCurrentGroup();

            EnsureFolder("Assets/Sprites", "Generated");
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets", "Materials");

            Sprite proceduralCircle = CreateOrLoadProceduralSprite(CircleSpritePath, isRing: false);
            Sprite proceduralRing = CreateOrLoadProceduralSprite(RingSpritePath, isRing: true);
            Material sliderMaterial = CreateOrLoadSliderMaterial();

            Sprite osuDiscSprite = LoadNormalizedSprite(OsuDiscSpritePath, worldSize: 0.90f, isOpaque: false) ?? proceduralCircle;
            Sprite osuApproachSprite = LoadNormalizedSprite(OsuApproachSpritePath, worldSize: 0.96f, isOpaque: false) ?? proceduralRing;
            Sprite osuRingGlowSprite = LoadNormalizedSprite(OsuRingGlowSpritePath, worldSize: 1.15f, isOpaque: false);
            Sprite osuReverseArrowSprite = LoadNormalizedSprite(OsuReverseArrowSpritePath, worldSize: 1.0f, isOpaque: false);
            Sprite spinnerGlowSprite = LoadNormalizedSprite(OsuSpinnerGlowSpritePath, worldSize: 0f, isOpaque: false);
            Sprite cursorSprite = LoadNormalizedSprite(OsuCursorSpritePath, worldSize: 1.2f, isOpaque: false, customPivot: new Vector2(0.06f, 0.95f)) ?? proceduralCircle;
            Texture2D cursorTrailTexture = LoadCursorTrailTexture();
            Sprite osuDefaultBgSprite = LoadNormalizedSprite(OsuDefaultBgPath, worldSize: 0f, isOpaque: true);

            Sprite discSprite = LoadNormalizedSprite(SkinHitCirclePath, worldSize: 0.90f, isOpaque: false) ?? osuDiscSprite;
            Sprite overlaySprite = LoadNormalizedSprite(SkinHitCircleOverlayPath, worldSize: 0.90f, isOpaque: false) ?? osuRingGlowSprite;
            Sprite approachSprite = LoadNormalizedSprite(SkinApproachPath, worldSize: 1.05f, isOpaque: false) ?? osuApproachSprite;
            Sprite reverseArrowSprite = LoadNormalizedSprite(SkinReverseArrowPath, worldSize: 1.43f, isOpaque: false) ?? osuReverseArrowSprite;
            Sprite sliderBallSprite = LoadNormalizedSprite(SkinSliderBallPath, worldSize: 1.23f, isOpaque: false) ?? discSprite;
            Sprite sliderFollowCircleSprite = LoadNormalizedSprite(SkinSliderFollowCirclePath, worldSize: 1.34f, isOpaque: false);
            Sprite spinnerDiscSprite = LoadNormalizedSprite(SkinSpinnerCirclePath, worldSize: 6.20f, isOpaque: false) ?? discSprite;
            Sprite defaultBgSprite = LoadNormalizedSprite(SkinDefaultBgPath, worldSize: 0f, isOpaque: true) ?? osuDefaultBgSprite;

            Sprite perfectSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkinHit300Path) ?? LoadJudgmentSpriteAsSingle(PerfectSpritePath);
            Sprite greatSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkinHit100Path) ?? LoadJudgmentSpriteAsSingle(GreatSpritePath);
            Sprite goodSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkinHit50Path) ?? LoadJudgmentSpriteAsSingle(GoodSpritePath);
            Sprite missSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkinHit0Path) ?? LoadJudgmentSpriteAsSingle(MissSpritePath);

            GameObject targetCirclePrefab = CreateOrUpdateTargetCirclePrefab(discSprite, approachSprite, overlaySprite);
            GameObject sliderObjectPrefab = CreateOrUpdateSliderObjectPrefab(discSprite, approachSprite, overlaySprite, sliderBallSprite, sliderFollowCircleSprite, reverseArrowSprite, sliderMaterial);
            GameObject spinnerObjectPrefab = CreateOrUpdateSpinnerObjectPrefab(spinnerDiscSprite, overlaySprite, approachSprite, spinnerGlowSprite);
            JudgmentPopup judgmentPopupPrefab = CreateOrUpdateJudgmentPopupPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            SetupSceneObjects(
                targetCirclePrefab,
                sliderObjectPrefab,
                spinnerObjectPrefab,
                judgmentPopupPrefab,
                perfectSprite,
                greatSprite,
                goodSprite,
                missSprite,
                osuDiscSprite,
                spinnerDiscSprite,
                overlaySprite,
                osuRingGlowSprite,
                approachSprite,
                spinnerGlowSprite,
                proceduralCircle,
                cursorSprite,
                cursorTrailTexture,
                defaultBgSprite,
                sliderMaterial);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Undo.CollapseUndoOperations(undoGroup);

            Debug.Log("[GameplaySetupBuilder] Setup Gameplay & Prefabs berhasil dijalankan.");
        }

        private static void EnsureFolder(string parentFolder, string newFolderName)
        {
            string combined = $"{parentFolder}/{newFolderName}";
            if (!AssetDatabase.IsValidFolder(combined))
            {
                AssetDatabase.CreateFolder(parentFolder, newFolderName);
            }
        }

        private static Sprite CreateOrLoadProceduralSprite(string assetPath, bool isRing)
        {
            Texture2D texture = GenerateProceduralCircleTexture(ProceduralTextureSize, isRing);
            byte[] pngData = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);

            string directory = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(assetPath, pngData);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ProceduralPixelsPerUnit;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Texture2D GenerateProceduralCircleTexture(int size, bool isRing)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false);
            Color[] pixels = new Color[size * size];

            float center = (size - 1) * 0.5f;
            float outerRadius = isRing ? size * 0.48f : size * 0.45f;
            float innerRadius = size * 0.42f;
            float feather = 2.0f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    float alpha;
                    if (isRing)
                    {
                        float outerAlpha = 1f - SmoothStepRange(outerRadius - feather, outerRadius + feather, dist);
                        float innerAlpha = SmoothStepRange(innerRadius - feather, innerRadius + feather, dist);
                        alpha = Mathf.Clamp01(outerAlpha * innerAlpha);
                    }
                    else
                    {
                        alpha = 1f - SmoothStepRange(outerRadius - feather, outerRadius + feather, dist);
                    }

                    pixels[y * size + x] = alpha <= 0.001f
                        ? Color.clear
                        : new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static float SmoothStepRange(float edge0, float edge1, float value)
        {
            float t = Mathf.Clamp01((value - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static Material CreateOrLoadSliderMaterial()
        {
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(SliderMaterialPath);
            if (existing != null)
            {
                return existing;
            }

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            }

            Material mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, SliderMaterialPath);
            return mat;
        }

        private static GameObject CreateOrUpdateTargetCirclePrefab(Sprite circleSprite, Sprite ringSprite, Sprite ringGlowSprite)
        {
            GameObject root = new GameObject("TargetCirclePrefab", typeof(SpriteRenderer), typeof(TargetCircle));
            SpriteRenderer rootRenderer = root.GetComponent<SpriteRenderer>();
            rootRenderer.sprite = circleSprite;
            rootRenderer.color = new Color(0f, 0.9f, 1f, 1f);
            rootRenderer.sortingOrder = 4;

            if (ringGlowSprite != null)
            {
                GameObject overlayObj = new GameObject("CircleOverlay", typeof(SpriteRenderer));
                overlayObj.transform.SetParent(root.transform, false);
                SpriteRenderer overlayRenderer = overlayObj.GetComponent<SpriteRenderer>();
                overlayRenderer.sprite = ringGlowSprite;
                overlayRenderer.color = new Color(1f, 1f, 1f, 0.85f);
                overlayRenderer.sortingOrder = 5;
            }

            GameObject approachObj = new GameObject("ApproachCircle", typeof(SpriteRenderer));
            approachObj.transform.SetParent(root.transform, false);
            SpriteRenderer approachRenderer = approachObj.GetComponent<SpriteRenderer>();
            approachRenderer.sprite = ringSprite;
            approachRenderer.color = Color.white;
            approachRenderer.sortingOrder = 7;

            TargetCircle targetCircle = root.GetComponent<TargetCircle>();
            SerializedObject serializedCircle = new SerializedObject(targetCircle);
            serializedCircle.FindProperty("approachCircle").objectReferenceValue = approachObj.transform;
            serializedCircle.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, TargetCirclePrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateOrUpdateSliderObjectPrefab(
            Sprite circleSprite,
            Sprite ringSprite,
            Sprite ringGlowSprite,
            Sprite followBallSprite,
            Sprite sliderFollowCircleSprite,
            Sprite reverseArrowSprite,
            Material sliderMaterial)
        {
            GameObject root = new GameObject("SliderObjectPrefab", typeof(LineRenderer), typeof(SliderObject));

            LineRenderer lineRenderer = root.GetComponent<LineRenderer>();
            lineRenderer.useWorldSpace = true;
            lineRenderer.positionCount = 2;
            lineRenderer.startWidth = 0.72f;
            lineRenderer.endWidth = 0.72f;
            lineRenderer.numCornerVertices = 6;
            lineRenderer.numCapVertices = 8;
            lineRenderer.startColor = new Color(0.16f, 0.22f, 0.36f, 0.90f);
            lineRenderer.endColor = new Color(0.08f, 0.12f, 0.24f, 0.90f);
            lineRenderer.sortingOrder = 1;
            if (sliderMaterial != null)
            {
                lineRenderer.sharedMaterial = sliderMaterial;
            }

            GameObject borderObj = new GameObject("SliderBorder", typeof(LineRenderer));
            borderObj.transform.SetParent(root.transform, false);
            LineRenderer borderRenderer = borderObj.GetComponent<LineRenderer>();
            borderRenderer.useWorldSpace = true;
            borderRenderer.positionCount = 2;
            borderRenderer.startWidth = 0.86f;
            borderRenderer.endWidth = 0.86f;
            borderRenderer.numCornerVertices = 6;
            borderRenderer.numCapVertices = 8;
            borderRenderer.startColor = new Color(1f, 1f, 1f, 0.92f);
            borderRenderer.endColor = new Color(1f, 1f, 1f, 0.92f);
            borderRenderer.sortingOrder = 0;
            if (sliderMaterial != null)
            {
                borderRenderer.sharedMaterial = sliderMaterial;
            }

            GameObject sliderEndObj = new GameObject("SliderEnd", typeof(SpriteRenderer));
            sliderEndObj.transform.SetParent(root.transform, false);
            sliderEndObj.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
            SpriteRenderer endRenderer = sliderEndObj.GetComponent<SpriteRenderer>();
            endRenderer.sprite = circleSprite;
            endRenderer.color = new Color(0.08f, 0.12f, 0.24f, 0.92f);
            endRenderer.sortingOrder = 2;

            GameObject sliderHeadObj = new GameObject("SliderHead", typeof(SpriteRenderer));
            sliderHeadObj.transform.SetParent(root.transform, false);
            SpriteRenderer headRenderer = sliderHeadObj.GetComponent<SpriteRenderer>();
            headRenderer.sprite = circleSprite;
            headRenderer.color = new Color(0f, 0.9f, 1f, 1f);
            headRenderer.sortingOrder = 4;

            if (ringGlowSprite != null)
            {
                GameObject headOverlayObj = new GameObject("HeadOverlay", typeof(SpriteRenderer));
                headOverlayObj.transform.SetParent(sliderHeadObj.transform, false);
                SpriteRenderer headOverlayRenderer = headOverlayObj.GetComponent<SpriteRenderer>();
                headOverlayRenderer.sprite = ringGlowSprite;
                headOverlayRenderer.color = new Color(1f, 1f, 1f, 0.85f);
                headOverlayRenderer.sortingOrder = 5;
            }

            GameObject followBallObj = new GameObject("FollowBall", typeof(SpriteRenderer));
            followBallObj.transform.SetParent(root.transform, false);
            followBallObj.transform.localScale = new Vector3(0.55f, 0.55f, 1f);

            SpriteRenderer ballRenderer = followBallObj.GetComponent<SpriteRenderer>();
            ballRenderer.sprite = followBallSprite != null ? followBallSprite : circleSprite;
            ballRenderer.color = Color.white;
            ballRenderer.sortingOrder = 5;

            GameObject approachObj = new GameObject("ApproachCircle", typeof(SpriteRenderer));
            approachObj.transform.SetParent(root.transform, false);
            SpriteRenderer approachRenderer = approachObj.GetComponent<SpriteRenderer>();
            approachRenderer.sprite = ringSprite;
            approachRenderer.color = Color.white;
            approachRenderer.sortingOrder = 7;

            SliderObject sliderObject = root.GetComponent<SliderObject>();
            SerializedObject serializedSlider = new SerializedObject(sliderObject);
            serializedSlider.FindProperty("lineRenderer").objectReferenceValue = lineRenderer;
            serializedSlider.FindProperty("borderLineRenderer").objectReferenceValue = borderRenderer;
            serializedSlider.FindProperty("sliderHead").objectReferenceValue = sliderHeadObj.transform;
            serializedSlider.FindProperty("sliderEnd").objectReferenceValue = sliderEndObj.transform;
            serializedSlider.FindProperty("followBall").objectReferenceValue = followBallObj.transform;
            serializedSlider.FindProperty("approachCircle").objectReferenceValue = approachObj.transform;
            if (reverseArrowSprite != null)
            {
                serializedSlider.FindProperty("reverseArrowSprite").objectReferenceValue = reverseArrowSprite;
            }

            if (sliderFollowCircleSprite != null)
            {
                serializedSlider.FindProperty("sliderFollowCircleSprite").objectReferenceValue = sliderFollowCircleSprite;
            }

            serializedSlider.FindProperty("approachEndScale").floatValue = 1f;
            serializedSlider.FindProperty("singleSlideDurationMs").floatValue = 500f;
            serializedSlider.FindProperty("slides").intValue = 1;
            serializedSlider.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, SliderObjectPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Sprite LoadNormalizedSprite(
            string assetPath,
            float worldSize,
            bool isOpaque,
            Vector2? customPivot = null)
        {
            if (!File.Exists(assetPath))
            {
                return null;
            }

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                float targetPpu = 100f;
                if (worldSize > 0f)
                {
                    byte[] rawBytes = File.ReadAllBytes(assetPath);
                    Texture2D tempTex = new Texture2D(2, 2);
                    int maxDim = tempTex.LoadImage(rawBytes) ? Mathf.Max(tempTex.width, tempTex.height) : 256;
                    Object.DestroyImmediate(tempTex);
                    targetPpu = maxDim / worldSize;
                }

                bool needsReimport = importer.textureType != TextureImporterType.Sprite ||
                                    importer.spriteImportMode != SpriteImportMode.Single ||
                                    Mathf.Abs(importer.spritePixelsPerUnit - targetPpu) > 0.5f ||
                                    importer.alphaIsTransparency != !isOpaque ||
                                    importer.mipmapEnabled;

                if (customPivot.HasValue)
                {
                    needsReimport = needsReimport || (importer.spritePivot - customPivot.Value).sqrMagnitude > 0.0001f;
                }

                if (needsReimport)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = targetPpu;
                    importer.alphaIsTransparency = !isOpaque;
                    importer.mipmapEnabled = false;

                    if (customPivot.HasValue)
                    {
                        TextureImporterSettings settings = new TextureImporterSettings();
                        importer.ReadTextureSettings(settings);
                        settings.spriteAlignment = (int)SpriteAlignment.Custom;
                        settings.spritePivot = customPivot.Value;
                        importer.SetTextureSettings(settings);
                    }

                    importer.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Sprite LoadJudgmentSpriteAsSingle(string assetPath)
        {
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer &&
                importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 200f;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Texture2D LoadCursorTrailTexture()
        {
            if (!File.Exists(OsuCursorTrailPath))
            {
                return null;
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(OsuCursorTrailPath);
        }

        private static GameObject CreateOrUpdateSpinnerObjectPrefab(
            Sprite discSprite,
            Sprite ringGlowSprite,
            Sprite approachSprite,
            Sprite spinnerGlowSprite)
        {
            GameObject root = new GameObject("SpinnerObjectPrefab", typeof(SpinnerObject));
            SpinnerObject spinner = root.GetComponent<SpinnerObject>();
            SerializedObject serialized = new SerializedObject(spinner);
            serialized.FindProperty("discSprite").objectReferenceValue = discSprite;
            serialized.FindProperty("ringGlowSprite").objectReferenceValue = ringGlowSprite;
            serialized.FindProperty("approachSprite").objectReferenceValue = approachSprite;
            serialized.FindProperty("spinnerGlowSprite").objectReferenceValue = spinnerGlowSprite;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, SpinnerObjectPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static JudgmentPopup CreateOrUpdateJudgmentPopupPrefab()
        {
            GameObject root = new GameObject("JudgmentPopupPrefab", typeof(SpriteRenderer), typeof(JudgmentPopup));
            SpriteRenderer renderer = root.GetComponent<SpriteRenderer>();
            renderer.sortingOrder = 10;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, JudgmentPopupPrefabPath);
            Object.DestroyImmediate(root);
            return prefab != null ? prefab.GetComponent<JudgmentPopup>() : null;
        }

        private static void SetupSceneObjects(
            GameObject targetCirclePrefab,
            GameObject sliderObjectPrefab,
            GameObject spinnerObjectPrefab,
            JudgmentPopup judgmentPopupPrefab,
            Sprite perfectSprite,
            Sprite greatSprite,
            Sprite goodSprite,
            Sprite missSprite,
            Sprite followPointSprite,
            Sprite spinnerDiscSprite,
            Sprite spinnerRingGlowSprite,
            Sprite gameplayGlowSprite,
            Sprite spinnerApproachSprite,
            Sprite spinnerGlowSprite,
            Sprite gameplayDotSprite,
            Sprite menuCursorSprite,
            Texture2D cursorTrailTexture,
            Sprite defaultBgSprite,
            Material sliderMaterial)
        {
            Canvas canvas = FindOrCreateCanvas();
            GameObject managerObj = FindOrCreateGameManagerObject();

            GameManager gameManager = EnsureComponent<GameManager>(managerObj);
            AudioManager audioManager = EnsureComponent<AudioManager>(managerObj);
            TargetSpawner targetSpawner = EnsureComponent<TargetSpawner>(managerObj);
            BackgroundController backgroundController = EnsureComponent<BackgroundController>(managerObj);
            UIManager uiManager = EnsureComponent<UIManager>(managerObj);

            Transform mainMenuPanelTransform = canvas.transform.Find("MainMenuPanel");
            GameObject mainMenuPanel = mainMenuPanelTransform != null ? mainMenuPanelTransform.gameObject : null;

            GameObject hudPanel = CreateHudPanel(
                canvas.transform,
                out TMP_Text scoreText,
                out TMP_Text comboText,
                out TMP_Text accuracyText);

            GameObject resultPanel = CreateResultPanel(
                canvas.transform,
                gameManager,
                out TMP_Text resultScoreText,
                out TMP_Text resultMaxComboText,
                out TMP_Text resultAccuracyText,
                out TMP_Text resultGradeText,
                out TMP_Text resultJudgmentsText);

            WireGameManager(
                gameManager,
                uiManager,
                audioManager,
                targetSpawner,
                judgmentPopupPrefab,
                perfectSprite,
                greatSprite,
                goodSprite,
                missSprite);
            WireAudioManager(audioManager);
            WireBackgroundController(backgroundController, defaultBgSprite);
            WireTargetSpawner(
                targetSpawner,
                audioManager,
                gameManager,
                backgroundController,
                targetCirclePrefab,
                sliderObjectPrefab,
                spinnerObjectPrefab,
                followPointSprite,
                spinnerDiscSprite,
                spinnerRingGlowSprite,
                spinnerApproachSprite,
                spinnerGlowSprite);
            WireUIManager(
                uiManager,
                mainMenuPanel,
                hudPanel,
                resultPanel,
                scoreText,
                comboText,
                accuracyText,
                resultScoreText,
                resultMaxComboText,
                resultAccuracyText,
                resultGradeText,
                resultJudgmentsText);

            WireMainMenuPlayButton(mainMenuPanel, gameManager);
            EnsureMenuButtonsHover(mainMenuPanel);
            EnsureMenuButtonsHover(resultPanel);
            EnsureGameplayCursor(
                gameplayDotSprite,
                gameplayGlowSprite,
                menuCursorSprite,
                cursorTrailTexture,
                sliderMaterial);
            Selection.activeGameObject = managerObj;
        }

        private static void WireAudioManager(AudioManager audioManager)
        {
            if (audioManager == null)
            {
                return;
            }

            SerializedObject serialized = new SerializedObject(audioManager);
            AssignAudioClipWithFallback(serialized, "defaultHitSound", SkinHitNormalPath, OsuHitNormalPath);
            AssignAudioClipWithFallback(serialized, "whistleHitSound", SkinHitWhistlePath, OsuHitWhistlePath);
            AssignAudioClipWithFallback(serialized, "finishHitSound", SkinHitFinishPath, OsuHitFinishPath);
            AssignAudioClipWithFallback(serialized, "clapHitSound", SkinHitClapPath, OsuHitClapPath);
            AssignAudioClipWithFallback(serialized, "sliderTickSound", OsuSliderTickPath, OsuSliderTickPath);
            AssignAudioClipWithFallback(serialized, "comboBreakSound", SkinComboBreakPath, OsuComboBreakPath);
            AssignAudioClipWithFallback(serialized, "uiHoverSound", SkinUiHoverPath, OsuUiHoverPath);
            AssignAudioClipWithFallback(serialized, "uiClickSound", SkinUiClickPath, OsuUiClickPath);
            AssignAudioClipWithFallback(serialized, "welcomeSound", SkinWelcomePath, string.Empty);
            AssignAudioClipWithFallback(serialized, "failSound", SkinFailSoundPath, string.Empty);
            AssignAudioClipWithFallback(serialized, "selectDifficultySound", SkinSelectDifficultyPath, string.Empty);
            AssignAudioClipWithFallback(serialized, "menuBackSound", SkinMenuBackPath, string.Empty);
            AssignAudioClipWithFallback(serialized, "seeyaSound", SkinSeeyaPath, string.Empty);
            serialized.ApplyModifiedProperties();
        }

        private static void AssignAudioClipWithFallback(
            SerializedObject serialized,
            string propertyName,
            string primaryAssetPath,
            string fallbackAssetPath)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(primaryAssetPath)
                ?? AssetDatabase.LoadAssetAtPath<AudioClip>(fallbackAssetPath);
            if (clip != null)
            {
                SerializedProperty prop = serialized.FindProperty(propertyName);
                if (prop != null)
                {
                    prop.objectReferenceValue = clip;
                }
            }
        }

        private static void WireBackgroundController(BackgroundController backgroundController, Sprite defaultBgSprite)
        {
            if (backgroundController == null || defaultBgSprite == null)
            {
                return;
            }

            SerializedObject serialized = new SerializedObject(backgroundController);
            SerializedProperty prop = serialized.FindProperty("defaultBackgroundSprite");
            if (prop != null)
            {
                prop.objectReferenceValue = defaultBgSprite;
                serialized.ApplyModifiedProperties();
            }
        }

        private static Canvas FindOrCreateCanvas()
        {
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas != null)
            {
                return canvas;
            }

            GameObject canvasObj = new GameObject(
                "Canvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasObj, "Create Canvas");

            canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            EnsureEventSystemFallback();
            return canvas;
        }

        private static void EnsureEventSystemFallback()
        {
            if (Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() != null)
            {
                return;
            }

            GameObject eventSystemObj = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
            Undo.RegisterCreatedObjectUndo(eventSystemObj, "Create EventSystem");
#if ENABLE_INPUT_SYSTEM
            Undo.AddComponent<InputSystemUIInputModule>(eventSystemObj);
#else
            Undo.AddComponent<StandaloneInputModule>(eventSystemObj);
#endif
        }

        private static GameObject FindOrCreateGameManagerObject()
        {
            GameManager existingGm = Object.FindAnyObjectByType<GameManager>();
            if (existingGm != null)
            {
                return existingGm.gameObject;
            }

            GameObject existingByName = GameObject.Find("GameManager");
            if (existingByName != null)
            {
                return existingByName;
            }

            GameObject go = new GameObject("GameManager");
            Undo.RegisterCreatedObjectUndo(go, "Create GameManager");
            return go;
        }

        private static T EnsureComponent<T>(GameObject target) where T : Component
        {
            T comp = target.GetComponent<T>();
            if (comp == null)
            {
                comp = Undo.AddComponent<T>(target);
            }

            return comp;
        }

        private static GameObject CreateHudPanel(
            Transform canvasTransform,
            out TMP_Text scoreText,
            out TMP_Text comboText,
            out TMP_Text accuracyText)
        {
            RemoveExistingChild(canvasTransform, "HUDPanel");

            GameObject hudPanel = CreateFullStretchPanel("HUDPanel", canvasTransform);

            scoreText = CreateTmpText(
                "ScoreText",
                hudPanel.transform,
                "Score: 0",
                42f,
                TextAlignmentOptions.TopRight,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-60f, -40f),
                new Vector2(600f, 70f));

            accuracyText = CreateTmpText(
                "AccuracyText",
                hudPanel.transform,
                "100.00%",
                32f,
                TextAlignmentOptions.TopRight,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-60f, -105f),
                new Vector2(450f, 55f));

            comboText = CreateTmpText(
                "ComboText",
                hudPanel.transform,
                "0x",
                54f,
                TextAlignmentOptions.BottomLeft,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(60f, 45f),
                new Vector2(400f, 80f));

            hudPanel.SetActive(false);
            return hudPanel;
        }

        private static GameObject CreateResultPanel(
            Transform canvasTransform,
            GameManager gameManager,
            out TMP_Text resultScoreText,
            out TMP_Text resultMaxComboText,
            out TMP_Text resultAccuracyText,
            out TMP_Text resultGradeText,
            out TMP_Text resultJudgmentsText)
        {
            RemoveExistingChild(canvasTransform, "ResultPanel");

            GameObject resultPanel = CreateFullStretchPanel("ResultPanel", canvasTransform);
            Image backdrop = resultPanel.AddComponent<Image>();
            backdrop.color = new Color(0.04f, 0.05f, 0.09f, 0.88f);

            GameObject card = new GameObject("ResultCard", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(card, "Create ResultCard");
            Undo.SetTransformParent(card.transform, resultPanel.transform, "Parent ResultCard");

            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = Vector2.zero;
            cardRect.sizeDelta = new Vector2(780f, 540f);
            cardRect.localScale = Vector3.one;

            Image cardBg = card.GetComponent<Image>();
            cardBg.color = new Color(0.11f, 0.13f, 0.2f, 0.96f);

            CreateTmpText(
                "ResultTitleText",
                card.transform,
                "RESULT",
                46f,
                TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -28f),
                new Vector2(400f, 65f));

            resultGradeText = CreateTmpText(
                "ResultGradeText",
                card.transform,
                "S",
                120f,
                TextAlignmentOptions.Center,
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(150f, 25f),
                new Vector2(200f, 180f));
            resultGradeText.color = new Color(1f, 0.84f, 0.25f, 1f);

            resultScoreText = CreateTmpText(
                "ResultScoreText",
                card.transform,
                "Score: 0",
                34f,
                TextAlignmentOptions.Left,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(-90f, 85f),
                new Vector2(420f, 50f));

            resultMaxComboText = CreateTmpText(
                "ResultMaxComboText",
                card.transform,
                "Max Combo: 0x",
                30f,
                TextAlignmentOptions.Left,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(-90f, 30f),
                new Vector2(420f, 45f));

            resultAccuracyText = CreateTmpText(
                "ResultAccuracyText",
                card.transform,
                "Accuracy: 100.00%",
                30f,
                TextAlignmentOptions.Left,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(-90f, -25f),
                new Vector2(420f, 45f));

            resultJudgmentsText = CreateTmpText(
                "ResultJudgmentsText",
                card.transform,
                "Perfect: 0  |  Great: 0  |  Good: 0  |  Miss: 0",
                24f,
                TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -105f),
                new Vector2(700f, 45f));

            Button retryButton = CreateActionButton(
                "RetryButton",
                card.transform,
                "Retry",
                new Vector2(-130f, -195f),
                new Color(0.14f, 0.62f, 0.85f, 1f));
            BindVoidListener(retryButton, gameManager, gameManager.StartGame);

            Button menuButton = CreateActionButton(
                "MenuButton",
                card.transform,
                "Menu",
                new Vector2(130f, -195f),
                new Color(0.35f, 0.38f, 0.48f, 1f));
            BindVoidListener(menuButton, gameManager, gameManager.ReturnToMenu);

            resultPanel.SetActive(false);
            return resultPanel;
        }

        private static void RemoveExistingChild(Transform parent, string childName)
        {
            Transform existing = parent.Find(childName);
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing.gameObject);
            }
        }

        private static GameObject CreateFullStretchPanel(string name, Transform parent)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(panel, $"Create {name}");
            Undo.SetTransformParent(panel.transform, parent, $"Parent {name}");

            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;

            return panel;
        }

        private static TMP_Text CreateTmpText(
            string name,
            Transform parent,
            string defaultText,
            float fontSize,
            TextAlignmentOptions alignment,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            Undo.SetTransformParent(go.transform, parent, $"Parent {name}");

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
            rect.localScale = Vector3.one;

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = defaultText;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = Color.white;
            tmp.raycastTarget = false;

            return tmp;
        }

        private static Button CreateActionButton(
            string name,
            Transform parent,
            string label,
            Vector2 anchoredPosition,
            Color backgroundColor)
        {
            GameObject buttonObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            Undo.RegisterCreatedObjectUndo(buttonObj, $"Create {name}");
            Undo.SetTransformParent(buttonObj.transform, parent, $"Parent {name}");

            RectTransform rect = buttonObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = new Vector2(210f, 64f);
            rect.localScale = Vector3.one;

            Image image = buttonObj.GetComponent<Image>();
            image.color = backgroundColor;

            CreateTmpText(
                "Label",
                buttonObj.transform,
                label,
                28f,
                TextAlignmentOptions.Center,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero);

            return buttonObj.GetComponent<Button>();
        }

        private static void WireGameManager(
            GameManager gameManager,
            UIManager uiManager,
            AudioManager audioManager,
            TargetSpawner targetSpawner,
            JudgmentPopup judgmentPopupPrefab,
            Sprite perfectSprite,
            Sprite greatSprite,
            Sprite goodSprite,
            Sprite missSprite)
        {
            SerializedObject serialized = new SerializedObject(gameManager);
            serialized.FindProperty("uiManager").objectReferenceValue = uiManager;
            serialized.FindProperty("audioManager").objectReferenceValue = audioManager;
            serialized.FindProperty("targetSpawner").objectReferenceValue = targetSpawner;
            serialized.FindProperty("judgmentPopupPrefab").objectReferenceValue = judgmentPopupPrefab;
            serialized.FindProperty("perfectPopupSprite").objectReferenceValue = perfectSprite;
            serialized.FindProperty("greatPopupSprite").objectReferenceValue = greatSprite;
            serialized.FindProperty("goodPopupSprite").objectReferenceValue = goodSprite;
            serialized.FindProperty("missPopupSprite").objectReferenceValue = missSprite;
            serialized.ApplyModifiedProperties();
        }

        private static void WireTargetSpawner(
            TargetSpawner targetSpawner,
            AudioManager audioManager,
            GameManager gameManager,
            BackgroundController backgroundController,
            GameObject targetCirclePrefab,
            GameObject sliderObjectPrefab,
            GameObject spinnerObjectPrefab,
            Sprite followPointSprite,
            Sprite spinnerDiscSprite,
            Sprite spinnerRingGlowSprite,
            Sprite spinnerApproachSprite,
            Sprite spinnerGlowSprite)
        {
            SerializedObject serialized = new SerializedObject(targetSpawner);
            serialized.FindProperty("audioManager").objectReferenceValue = audioManager;
            serialized.FindProperty("gameManager").objectReferenceValue = gameManager;
            serialized.FindProperty("backgroundController").objectReferenceValue = backgroundController;
            serialized.FindProperty("targetCirclePrefab").objectReferenceValue = targetCirclePrefab;
            serialized.FindProperty("sliderObjectPrefab").objectReferenceValue = sliderObjectPrefab;
            serialized.FindProperty("spinnerObjectPrefab").objectReferenceValue = spinnerObjectPrefab;
            serialized.FindProperty("followPointSprite").objectReferenceValue = followPointSprite;
            serialized.FindProperty("spinnerDiscSprite").objectReferenceValue = spinnerDiscSprite;
            serialized.FindProperty("spinnerRingGlowSprite").objectReferenceValue = spinnerRingGlowSprite;
            serialized.FindProperty("spinnerApproachSprite").objectReferenceValue = spinnerApproachSprite;
            serialized.FindProperty("spinnerGlowSprite").objectReferenceValue = spinnerGlowSprite;
            serialized.ApplyModifiedProperties();
        }

        private static void WireUIManager(
            UIManager uiManager,
            GameObject mainMenuPanel,
            GameObject hudPanel,
            GameObject resultPanel,
            TMP_Text scoreText,
            TMP_Text comboText,
            TMP_Text accuracyText,
            TMP_Text resultScoreText,
            TMP_Text resultMaxComboText,
            TMP_Text resultAccuracyText,
            TMP_Text resultGradeText,
            TMP_Text resultJudgmentsText)
        {
            SerializedObject serialized = new SerializedObject(uiManager);
            serialized.FindProperty("mainMenuPanel").objectReferenceValue = mainMenuPanel;
            serialized.FindProperty("hudPanel").objectReferenceValue = hudPanel;
            serialized.FindProperty("resultPanel").objectReferenceValue = resultPanel;
            serialized.FindProperty("scoreText").objectReferenceValue = scoreText;
            serialized.FindProperty("comboText").objectReferenceValue = comboText;
            serialized.FindProperty("accuracyText").objectReferenceValue = accuracyText;
            serialized.FindProperty("resultScoreText").objectReferenceValue = resultScoreText;
            serialized.FindProperty("resultMaxComboText").objectReferenceValue = resultMaxComboText;
            serialized.FindProperty("resultAccuracyText").objectReferenceValue = resultAccuracyText;
            serialized.FindProperty("resultGradeText").objectReferenceValue = resultGradeText;
            serialized.FindProperty("resultJudgmentsText").objectReferenceValue = resultJudgmentsText;

            AssignSpriteIfExists(serialized, "rankingPanelSprite", SkinRankingPanelPath);
            AssignSpriteIfExists(serialized, "gradeXSprite", SkinRankingXPath);
            AssignSpriteIfExists(serialized, "gradeSSprite", SkinRankingSPath);
            AssignSpriteIfExists(serialized, "gradeASprite", SkinRankingAPath);
            AssignSpriteIfExists(serialized, "gradeBSprite", SkinRankingBPath);
            AssignSpriteIfExists(serialized, "gradeCSprite", SkinRankingCPath);
            AssignSpriteIfExists(serialized, "gradeDSprite", SkinRankingDPath);
            AssignSpriteIfExists(serialized, "rankingPerfectSprite", SkinRankingPerfectPath);
            AssignSpriteIfExists(serialized, "rankingRetrySprite", SkinRankingRetryPath);
            AssignAudioClipWithFallback(serialized, "applauseSound", SkinApplausePath, string.Empty);

            AssignSpriteIfExists(serialized, "pauseOverlaySprite", SkinPauseOverlayPath);
            AssignSpriteIfExists(serialized, "failBackgroundSprite", SkinFailBackgroundPath);
            AssignAudioClipWithFallback(serialized, "pauseHoverSound", SkinPauseHoverPath, string.Empty);
            AssignAudioClipWithFallback(serialized, "pauseContinueClickSound", SkinPauseContinueClickPath, string.Empty);
            AssignAudioClipWithFallback(serialized, "pauseRetryClickSound", SkinPauseRetryClickPath, string.Empty);
            AssignAudioClipWithFallback(serialized, "pauseBackClickSound", SkinPauseBackClickPath, string.Empty);

            AssignSpriteIfExists(serialized, "menuSnowSprite", SkinMenuSnowPath);
            AssignSpriteIfExists(serialized, "count3Sprite", SkinCount3Path);
            AssignSpriteIfExists(serialized, "count2Sprite", SkinCount2Path);
            AssignSpriteIfExists(serialized, "count1Sprite", SkinCount1Path);
            AssignSpriteIfExists(serialized, "goSprite", SkinGoPath);
            AssignAudioClipWithFallback(serialized, "count3Sound", SkinCount3AudioPath, string.Empty);
            AssignAudioClipWithFallback(serialized, "count2Sound", SkinCount2AudioPath, string.Empty);
            AssignAudioClipWithFallback(serialized, "count1Sound", SkinCount1AudioPath, string.Empty);
            AssignAudioClipWithFallback(serialized, "goSound", SkinGoAudioPath, string.Empty);

            AssignSpriteIfExists(serialized, "songSelectTopSprite", SkinSongSelectTopPath);
            AssignSpriteIfExists(serialized, "songSelectBottomSprite", SkinSongSelectBottomPath);
            AssignSpriteIfExists(serialized, "songCardBgSprite", SkinSongCardBgPath);
            AssignSpriteIfExists(serialized, "progressPieSprite", CircleSpritePath);
            serialized.ApplyModifiedProperties();
        }

        private static void AssignSpriteIfExists(SerializedObject serialized, string propertyName, string assetPath)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite != null)
            {
                SerializedProperty prop = serialized.FindProperty(propertyName);
                if (prop != null)
                {
                    prop.objectReferenceValue = sprite;
                }
            }
        }

        private static void WireMainMenuPlayButton(GameObject mainMenuPanel, GameManager gameManager)
        {
            if (mainMenuPanel == null)
            {
                Debug.LogWarning("[GameplaySetupBuilder] MainMenuPanel tidak ditemukan di Canvas. PlayButton belum disambungkan.");
                return;
            }

            Transform playTransform = mainMenuPanel.transform.Find("PlayButton");
            if (playTransform == null || !playTransform.TryGetComponent(out Button playButton))
            {
                Debug.LogWarning("[GameplaySetupBuilder] PlayButton tidak ditemukan di MainMenuPanel.");
                return;
            }

            BindVoidListener(playButton, gameManager, gameManager.StartGame);
        }

        private static void EnsureMenuButtonsHover(GameObject mainMenuPanel)
        {
            if (mainMenuPanel == null)
            {
                return;
            }

            Button[] buttons = mainMenuPanel.GetComponentsInChildren<Button>(includeInactive: true);
            foreach (Button button in buttons)
            {
                if (button.GetComponent<ModernButtonHover>() == null)
                {
                    Undo.AddComponent<ModernButtonHover>(button.gameObject);
                }
            }
        }

        private static void EnsureGameplayCursor(
            Sprite gameplayDotSprite,
            Sprite gameplayGlowSprite,
            Sprite menuCursorSprite,
            Texture2D cursorTrailTexture,
            Material trailMaterial)
        {
            CursorTrailController existing = Object.FindAnyObjectByType<CursorTrailController>();
            GameObject cursorObj = existing != null
                ? existing.gameObject
                : GameObject.Find("GameplayCursor");

            if (cursorObj == null)
            {
                cursorObj = new GameObject(
                    "GameplayCursor",
                    typeof(SpriteRenderer),
                    typeof(TrailRenderer),
                    typeof(CursorTrailController));
                Undo.RegisterCreatedObjectUndo(cursorObj, "Create GameplayCursor");
            }

            SpriteRenderer renderer = EnsureComponent<SpriteRenderer>(cursorObj);
            renderer.sprite = gameplayDotSprite;
            renderer.color = new Color(1f, 0.55f, 0.9f, 1f);
            renderer.sortingOrder = 21;

            TrailRenderer trail = EnsureComponent<TrailRenderer>(cursorObj);
            trail.time = 0.16f;
            trail.startWidth = 0.22f;
            trail.endWidth = 0.02f;
            trail.minVertexDistance = 0.04f;
            trail.sortingOrder = 19;
            if (trailMaterial != null)
            {
                trail.sharedMaterial = trailMaterial;
            }

            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.2f, 0.9f, 1f), 0f),
                    new GradientColorKey(new Color(1f, 0.4f, 0.85f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.85f, 0f),
                    new GradientAlphaKey(0f, 1f)
                });
            trail.colorGradient = gradient;

            CursorTrailController controller = EnsureComponent<CursorTrailController>(cursorObj);
            SerializedObject serializedCursor = new SerializedObject(controller);
            serializedCursor.FindProperty("baseScale").floatValue = 0.34f;
            serializedCursor.FindProperty("trailTexture").objectReferenceValue = cursorTrailTexture;
            serializedCursor.FindProperty("gameplayGlowSprite").objectReferenceValue = gameplayGlowSprite;
            serializedCursor.FindProperty("menuCursorSprite").objectReferenceValue = menuCursorSprite;
            serializedCursor.FindProperty("hideSystemCursorWhenPlaying").boolValue = true;
            serializedCursor.FindProperty("hideSystemCursorInMenu").boolValue = true;
            serializedCursor.ApplyModifiedProperties();
        }

        private static void BindVoidListener(Button button, Object target, UnityAction action)
        {
            if (button == null || target == null || action == null)
            {
                return;
            }

            Undo.RecordObject(button, $"Bind {button.name} OnClick");

            string methodName = action.Method.Name;
            for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            {
                if (button.onClick.GetPersistentTarget(i) == target &&
                    button.onClick.GetPersistentMethodName(i) == methodName)
                {
                    UnityEventTools.RemovePersistentListener(button.onClick, i);
                }
            }

            UnityEventTools.AddVoidPersistentListener(button.onClick, action);
            EditorUtility.SetDirty(button);
        }
    }
}
