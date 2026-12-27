using System;
using NEXUS.Camera;
using NEXUS.Gameplay.Combat;
using NEXUS.Gameplay.Health;
using NEXUS.Input;
using NEXUS.Player;
using NEXUS.Testing.Combat;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NEXUS.Testing.Combat.Editor
{
    /// <summary>Creates a reproducible sandbox scene and its test attack assets.</summary>
    public static class CombatTestSceneBuilder
    {
        private const string GeneratedFolder = "Assets/_NEXUS/Testing/Combat/Generated";
        private const string ScenePath = "Assets/Scenes/NEXUS_Combat_Test.unity";

        private const string EnvironmentLayer = "Environment";
        private const string PlayerLayer = "Player";
        private const string EnemyLayer = "Enemy";
        private const string PlayerHitboxLayer = "PlayerHitbox";
        private const string EnemyHitboxLayer = "EnemyHitbox";

        [MenuItem("NEXUS/Testing/Build Combat Test Scene")]
        public static void BuildCombatTestScene()
        {
            try
            {
                // Protect the user's current work before creating assets or replacing the active scene.
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;

                ValidateTagManagerCapacity();
                EnsureFolders();
                int environment = EnsureLayer(EnvironmentLayer);
                int playerLayer = EnsureLayer(PlayerLayer);
                int enemyLayer = EnsureLayer(EnemyLayer);
                int playerHitboxLayer = EnsureLayer(PlayerHitboxLayer);
                int enemyHitboxLayer = EnsureLayer(EnemyHitboxLayer);

                MeleeAttackDefinition playerAttack = CreateAttackAsset(
                    "PlayerMeleeAttack", 20f, 1.25f, new Vector3(0f, 1f, 1f),
                    1 << enemyHitboxLayer, 0.2f, 0.16f, 0.45f, 0.81f);
                MeleeAttackDefinition enemyAttack = CreateAttackAsset(
                    "EnemyMeleeAttack", 15f, 1.15f, new Vector3(0f, 1f, 1f),
                    1 << playerHitboxLayer, 0.35f, 0.16f, 0.5f, 1.01f);
                CreateAttackAsset("PlayerInstantTest", 20f, 1.25f,
                    new Vector3(0f, 1f, 1f), 1 << enemyHitboxLayer, 0f, 0.16f, 0.45f, 0.61f);
                CreateAttackAsset("EmptyMaskTest", 20f, 1.25f,
                    new Vector3(0f, 1f, 1f), 0, 0.2f, 0.16f, 0.45f, 0.81f);

                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                BuildEnvironment(environment);

                GameObject player;
                HealthComponent playerHealth;
                MobileTouchInputSource playerInput;
                PlayerLocomotionController locomotion;
                MeleeAttackController playerMelee;
                Transform playerRespawn;
                BuildPlayer(playerLayer, playerHitboxLayer, playerAttack,
                    out player, out playerHealth, out playerInput, out locomotion,
                    out playerMelee, out playerRespawn);

                EnemyBuildResult enemyA = BuildEnemy("Enemy_A", new Vector3(-2f, 0f, 4f),
                    enemyLayer, enemyHitboxLayer, player.transform, playerHealth, enemyAttack);
                EnemyBuildResult enemyB = BuildEnemy("Enemy_B", new Vector3(2f, 0f, 4f),
                    enemyLayer, enemyHitboxLayer, player.transform, playerHealth, enemyAttack);

                BuildCamera(environment, playerInput, locomotion, playerHealth);
                BuildUi(playerRespawn, locomotion, playerHealth, playerInput, enemyA, enemyB);

                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                EditorUtility.DisplayDialog("NEXUS Combat Test",
                    "NEXUS_Combat_Test ساخته شد. برای تست، صحنه را در Play Mode اجرا کنید.\n\n" +
                    "یادآوری: این صحنه یک sandbox است و نباید به Build Settings نسخه Release اضافه شود.",
                    "متوجه شدم");
                Debug.Log("NEXUS Test Harness: Scene generated at " + ScenePath);
            }
            catch (Exception exception)
            {
                Debug.LogError("NEXUS Test Harness scene generation failed: " + exception);
                EditorUtility.DisplayDialog("NEXUS Combat Test: Build Failed",
                    exception.Message, "OK");
            }
        }

        private sealed class EnemyBuildResult
        {
            public HealthComponent health;
            public EnemyBrain brain;
            public Transform respawnPoint;
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/_NEXUS/Testing/Combat", "Generated");
            EnsureFolder("Assets", "Scenes");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, child);
        }

        private static void ValidateTagManagerCapacity()
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0 || assets[0] == null)
                throw new InvalidOperationException(
                    "ProjectSettings/TagManager.asset پیدا نشد. ابتدا یک پروژه واقعی Unity بسازید و دوباره تلاش کنید.");

            SerializedObject manager = new SerializedObject(assets[0]);
            SerializedProperty layers = manager.FindProperty("layers");
            if (layers == null || !layers.isArray)
                throw new InvalidOperationException("ساختار layers در TagManager.asset معتبر نیست.");

            string[] requiredLayers =
            {
                EnvironmentLayer, PlayerLayer, EnemyLayer, PlayerHitboxLayer, EnemyHitboxLayer
            };

            int missingCount = 0;
            for (int requiredIndex = 0; requiredIndex < requiredLayers.Length; requiredIndex++)
            {
                bool found = false;
                for (int i = 8; i < layers.arraySize; i++)
                {
                    if (string.Equals(layers.GetArrayElementAtIndex(i).stringValue,
                        requiredLayers[requiredIndex], StringComparison.Ordinal))
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                    missingCount++;
            }

            int freeCount = 0;
            for (int i = 8; i < layers.arraySize; i++)
            {
                if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue))
                    freeCount++;
            }

            if (freeCount < missingCount)
                throw new InvalidOperationException(
                    "فضای خالی کافی برای لایه‌های موردنیاز وجود ندارد. " +
                    "نیاز: " + missingCount + "، موجود: " + freeCount +
                    ". هیچ پوشه یا Asset آزمایشی ساخته نشد.");
        }

        private static int EnsureLayer(string layerName)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
                throw new InvalidOperationException("ProjectSettings/TagManager.asset پیدا نشد.");

            SerializedObject manager = new SerializedObject(assets[0]);
            SerializedProperty layers = manager.FindProperty("layers");
            if (layers == null || !layers.isArray)
                throw new InvalidOperationException("ساختار layers در TagManager.asset معتبر نیست.");

            for (int i = 8; i < layers.arraySize; i++)
            {
                if (string.Equals(layers.GetArrayElementAtIndex(i).stringValue,
                    layerName, StringComparison.Ordinal))
                    return i;
            }

            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty slot = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(slot.stringValue))
                {
                    slot.stringValue = layerName;
                    manager.ApplyModifiedProperties();
                    return i;
                }
            }

            throw new InvalidOperationException("فضای خالی برای Layer '" + layerName + "' وجود ندارد.");
        }

        private static MeleeAttackDefinition CreateAttackAsset(
            string assetName, float damage, float radius, Vector3 center, int targetMask,
            float windup, float active, float recovery, float cooldown)
        {
            string path = GeneratedFolder + "/" + assetName + ".asset";
            MeleeAttackDefinition definition = AssetDatabase.LoadAssetAtPath<MeleeAttackDefinition>(path);
            bool isNew = definition == null;
            if (isNew)
                definition = ScriptableObject.CreateInstance<MeleeAttackDefinition>();

            // Rebuild deterministic test data on every run, including existing assets.
            SetFloat(definition, "damage", damage);
            SetFloat(definition, "radius", radius);
            SetVector3(definition, "localCenter", center);
            SetInt(definition, "targetLayers", targetMask);
            SetInt(definition, "triggerInteraction", (int)QueryTriggerInteraction.Collide);
            SetFloat(definition, "windup", windup);
            SetFloat(definition, "activeDuration", active);
            SetFloat(definition, "recovery", recovery);
            SetFloat(definition, "cooldown", cooldown);

            if (isNew)
                AssetDatabase.CreateAsset(definition, path);
            else
                EditorUtility.SetDirty(definition);

            return definition;
        }

        private static void BuildEnvironment(int environmentLayer)
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = new Vector3(0f, -0.05f, 0f);
            ground.transform.localScale = new Vector3(3f, 1f, 3f);
            ground.layer = environmentLayer;

            GameObject lightObject = new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        private static void BuildPlayer(
            int playerLayer, int playerHitboxLayer, MeleeAttackDefinition attack,
            out GameObject player, out HealthComponent health, out MobileTouchInputSource input,
            out PlayerLocomotionController locomotion, out MeleeAttackController melee,
            out Transform respawnPoint)
        {
            player = new GameObject("Player");
            player.layer = playerLayer;
            player.transform.position = Vector3.zero;

            CharacterController controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.9f, 0f);

            CreateVisualCapsule(player.transform, "PlayerVisual", playerLayer);
            CreateHitbox(player.transform, "PlayerHitbox", playerHitboxLayer);

            health = player.AddComponent<HealthComponent>();
            input = player.AddComponent<MobileTouchInputSource>();
            SetFloat(input, "movementRadiusDp", 72f);
            SetFloat(input, "movementDeadzone", 0.12f);
            locomotion = player.AddComponent<PlayerLocomotionController>();
            melee = player.AddComponent<MeleeAttackController>();

            GameObject target = new GameObject("CameraTarget");
            target.transform.SetParent(player.transform, false);
            target.transform.localPosition = new Vector3(0f, 1.55f, 0f);

            respawnPoint = new GameObject("PlayerSpawn").transform;
            respawnPoint.position = player.transform.position;

            SetObject(locomotion, "inputSourceComponent", input);
            SetObject(locomotion, "healthReadableComponent", health);
            SetObject(locomotion, "cameraTarget", target.transform);

            SetObject(melee, "attackDefinition", attack);
            SetObject(melee, "combatInputSourceComponent", input);
            SetObject(melee, "ownerHealthComponent", health);
        }

        private static EnemyBuildResult BuildEnemy(
            string enemyName, Vector3 position, int enemyLayer, int hitboxLayer,
            Transform target, HealthComponent targetHealth, MeleeAttackDefinition attack)
        {
            GameObject enemy = new GameObject(enemyName);
            enemy.layer = enemyLayer;
            enemy.transform.position = position;
            enemy.transform.LookAt(new Vector3(target.position.x, enemy.transform.position.y, target.position.z));

            CharacterController controller = enemy.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.4f;
            controller.center = new Vector3(0f, 0.9f, 0f);

            CreateVisualCapsule(enemy.transform, enemyName + "_Visual", enemyLayer);
            CreateHitbox(enemy.transform, enemyName + "_Hitbox", hitboxLayer);

            HealthComponent health = enemy.AddComponent<HealthComponent>();
            SetFloat(health, "maxHealth", 60f);
            SetFloat(health, "startingHealth", 60f);

            MeleeAttackController melee = enemy.AddComponent<MeleeAttackController>();
            SetObject(melee, "attackDefinition", attack);
            SetObject(melee, "ownerHealthComponent", health);

            EnemyBrain brain = enemy.AddComponent<EnemyBrain>();
            SetObject(brain, "target", target);
            SetObject(brain, "targetHealthComponent", targetHealth);
            SetObject(brain, "ownerHealthComponent", health);
            SetObject(brain, "meleeAttack", melee);

            Transform spawn = new GameObject(enemyName + "_Respawn").transform;
            spawn.position = position;

            return new EnemyBuildResult { health = health, brain = brain, respawnPoint = spawn };
        }

        private static void CreateVisualCapsule(Transform parent, string objectName, int layer)
        {
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = objectName;
            Collider collider = visual.GetComponent<Collider>();
            if (collider != null)
                UnityEngine.Object.DestroyImmediate(collider);
            visual.transform.SetParent(parent, false);
            visual.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            visual.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            visual.layer = layer;
        }

        private static void CreateHitbox(Transform parent, string objectName, int layer)
        {
            GameObject hitbox = new GameObject(objectName);
            hitbox.layer = layer;
            hitbox.transform.SetParent(parent, false);
            hitbox.transform.localPosition = new Vector3(0f, 1f, 0.45f);
            SphereCollider sphere = hitbox.AddComponent<SphereCollider>();
            sphere.radius = 0.45f;
            sphere.isTrigger = true;
        }

        private static void BuildCamera(
            int environmentLayer, MobileTouchInputSource input,
            PlayerLocomotionController locomotion, HealthComponent health)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 2f, -5f);
            UnityEngine.Camera camera = cameraObject.AddComponent<UnityEngine.Camera>();
            camera.fieldOfView = 60f;
            cameraObject.AddComponent<AudioListener>();

            NexusCameraController cameraController = cameraObject.AddComponent<NexusCameraController>();
            SetObject(cameraController, "cameraContextComponent", locomotion);
            SetObject(cameraController, "inputSourceComponent", input);
            SetObject(cameraController, "healthReadableComponent", health);
            SetFloat(cameraController, "targetHeight", 0f);
            SetInt(cameraController, "collisionMask", 1 << environmentLayer);
        }

        private static void BuildUi(
            Transform playerRespawn, PlayerLocomotionController playerLocomotion,
            HealthComponent playerHealth, MobileTouchInputSource playerInput,
            EnemyBuildResult enemyA, EnemyBuildResult enemyB)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<StandaloneInputModule>();

            GameObject canvasObject = new GameObject("UI_Canvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject safeRoot = new GameObject("SafeAreaRoot", typeof(RectTransform));
            safeRoot.transform.SetParent(canvasObject.transform, false);
            RectTransform safeRect = safeRoot.GetComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safeRoot.AddComponent<SafeAreaFitter>();

            GameObject panel = new GameObject("TestPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(safeRoot.transform, false);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0f, 1f);
            panelRect.anchorMax = new Vector2(0f, 1f);
            panelRect.pivot = new Vector2(0f, 1f);
            panelRect.anchoredPosition = new Vector2(20f, -20f);
            panelRect.sizeDelta = new Vector2(320f, 470f);
            panel.GetComponent<Image>().color = new Color(0.025f, 0.035f, 0.055f, 0.82f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            Text status = CreateText(panel.transform, "StatusText", font,
                new Vector2(16f, -16f), new Vector2(288f, 128f), 12, TextAnchor.UpperLeft);
            // The harness emits a compact, fixed eight-line HUD; truncate only as a final safeguard.
            status.verticalOverflow = VerticalWrapMode.Truncate;

            CombatTestHarness harness = safeRoot.AddComponent<CombatTestHarness>();
            SetObject(harness, "playerHealth", playerHealth);
            SetObject(harness, "playerRespawnPoint", playerRespawn);
            SetObject(harness, "playerLocomotion", playerLocomotion);
            SetFloat(harness, "testDamageAmount", 25f);
            SetObject(harness, "statusText", status);
            SetEnemyEntries(harness, enemyA, enemyB);

            Button damageButton = CreateButton(panel.transform, "Damage Player", font, 155f);
            Button nextButton = CreateButton(panel.transform, "Select Next Enemy", font, 215f);
            Button resetButton = CreateButton(panel.transform, "Reset Selected Enemy", font, 275f);
            Button pauseButton = CreateButton(panel.transform, "Pause / Resume", font, 335f);
            Button resetPlayerButton = CreateButton(panel.transform, "Reset Player", font, 395f);

            // Keep the attack control inside SafeAreaRoot, away from the left-side movement zone.
            Button attackButton = CreateButton(safeRoot.transform, "Player Attack", font, 0f);
            RectTransform attackRect = attackButton.GetComponent<RectTransform>();
            Vector2 bottomRight = new Vector2(1f, 0f);
            attackRect.anchorMin = bottomRight;
            attackRect.anchorMax = bottomRight;
            attackRect.pivot = bottomRight;
            attackRect.anchoredPosition = new Vector2(-24f, 24f);
            attackRect.sizeDelta = new Vector2(220f, 64f);

            Button jumpButton = CreateButton(safeRoot.transform, "Jump", font, 0f);
            RectTransform jumpRect = jumpButton.GetComponent<RectTransform>();
            jumpRect.anchorMin = bottomRight;
            jumpRect.anchorMax = bottomRight;
            jumpRect.pivot = bottomRight;
            jumpRect.anchoredPosition = new Vector2(-24f, 104f);
            jumpRect.sizeDelta = new Vector2(180f, 64f);

            Button cameraButton = CreateButton(safeRoot.transform, "Change Camera", font, 0f);
            RectTransform cameraRect = cameraButton.GetComponent<RectTransform>();
            cameraRect.anchorMin = bottomRight;
            cameraRect.anchorMax = bottomRight;
            cameraRect.pivot = bottomRight;
            cameraRect.anchoredPosition = new Vector2(-24f, 184f);
            cameraRect.sizeDelta = new Vector2(220f, 64f);

            UnityEventTools.AddPersistentListener(damageButton.onClick, harness.DamagePlayer);
            UnityEventTools.AddPersistentListener(nextButton.onClick, harness.SelectNextEnemy);
            UnityEventTools.AddPersistentListener(resetButton.onClick, harness.ResetSelectedEnemy);
            UnityEventTools.AddPersistentListener(pauseButton.onClick, harness.TogglePause);
            UnityEventTools.AddPersistentListener(resetPlayerButton.onClick, harness.ResetPlayer);
            UnityEventTools.AddPersistentListener(cameraButton.onClick, playerInput.PressCameraToggle);

            CombatJumpPointerRelay jumpRelay = jumpButton.gameObject.AddComponent<CombatJumpPointerRelay>();
            SetObject(jumpRelay, "inputSource", playerInput);

            CombatAttackPointerRelay attackRelay = attackButton.gameObject.AddComponent<CombatAttackPointerRelay>();
            SetObject(attackRelay, "inputSource", playerInput);
        }

        private static void SetEnemyEntries(
            CombatTestHarness harness, EnemyBuildResult enemyA, EnemyBuildResult enemyB)
        {
            SerializedObject serialized = new SerializedObject(harness);
            SerializedProperty array = serialized.FindProperty("enemies");
            array.arraySize = 2;
            SetEnemyEntry(array.GetArrayElementAtIndex(0), "Enemy_A", enemyA);
            SetEnemyEntry(array.GetArrayElementAtIndex(1), "Enemy_B", enemyB);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetEnemyEntry(SerializedProperty property, string label, EnemyBuildResult enemy)
        {
            property.FindPropertyRelative("label").stringValue = label;
            property.FindPropertyRelative("health").objectReferenceValue = enemy.health;
            property.FindPropertyRelative("brain").objectReferenceValue = enemy.brain;
            property.FindPropertyRelative("respawnPoint").objectReferenceValue = enemy.respawnPoint;
        }

        private static Text CreateText(
            Transform parent, string objectName, Font font, Vector2 position,
            Vector2 size, int fontSize, TextAnchor alignment)
        {
            GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Text text = textObject.GetComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static Button CreateButton(Transform parent, string label, Font font, float top)
        {
            GameObject buttonObject = new GameObject(label.Replace(" ", "") + "Button",
                typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(16f, -top);
            rect.sizeDelta = new Vector2(288f, 48f);

            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.12f, 0.27f, 0.42f, 0.96f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;

            Text labelText = CreateText(buttonObject.transform, "Label", font,
                Vector2.zero, new Vector2(288f, 48f), 18, TextAnchor.MiddleCenter);
            labelText.text = label;
            RectTransform labelRect = labelText.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }

        private static void SetObject(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
                throw new InvalidOperationException("Serialized field not found: " + target.GetType().Name + "." + propertyName);
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(UnityEngine.Object target, string propertyName, float value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
                throw new InvalidOperationException("Serialized field not found: " + target.GetType().Name + "." + propertyName);
            property.floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(UnityEngine.Object target, string propertyName, int value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
                throw new InvalidOperationException("Serialized field not found: " + target.GetType().Name + "." + propertyName);
            property.intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetVector3(UnityEngine.Object target, string propertyName, Vector3 value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
                throw new InvalidOperationException("Serialized field not found: " + target.GetType().Name + "." + propertyName);
            property.vector3Value = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
