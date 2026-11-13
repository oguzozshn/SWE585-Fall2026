using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// One-off editor tool: configures the Mixamo Paladin clips, builds its Animator Controller
// and attaches the model to the Player in the open scene.
public static class PaladinSetup
{
    private const string Folder = "Assets/Characters/Paladin/";
    private const string ControllerPath = Folder + "PaladinAnimator.controller";

    [MenuItem("Tools/Setup Paladin Character")]
    public static void Run()
    {
        AnimationClip idle = ConfigureClip(Folder + "Paladin_Idle.fbx", "Idle", true);
        AnimationClip walk = ConfigureClip(Folder + "Paladin_Walk.fbx", "Walk", true);
        AnimationClip push = ConfigureClip(Folder + "Paladin_Push.fbx", "Push", true);
        AnimationClip kick = ConfigureClip(Folder + "Paladin_Kick.fbx", "Kick", false);

        AnimatorController controller = BuildController(idle, walk, push, kick);
        AttachToPlayer(controller);
        Debug.Log("Paladin setup finished.");
    }

    [MenuItem("Tools/Extract Paladin Textures")]
    public static void ExtractTextures()
    {
        const string modelPath = Folder + "Paladin_Idle.fbx";
        const string textureFolder = Folder + "Textures";
        if (!AssetDatabase.IsValidFolder(textureFolder)) AssetDatabase.CreateFolder("Assets/Characters/Paladin", "Textures");

        var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
        importer.ExtractTextures(textureFolder);
        AssetDatabase.Refresh();
        importer.SaveAndReimport();
        Debug.Log("Paladin textures extracted.");
    }

    private static AnimationClip ConfigureClip(string path, string clipName, bool loop)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        ModelImporterClipAnimation[] clips = importer.clipAnimations.Length > 0
            ? importer.clipAnimations
            : importer.defaultClipAnimations;

        foreach (ModelImporterClipAnimation clip in clips)
        {
            clip.name = clipName;
            clip.loopTime = loop;
            // Keep the character in place; the Rigidbody moves the player
            clip.lockRootRotation = true;
            clip.lockRootHeightY = true;
            clip.lockRootPositionXZ = true;
            clip.keepOriginalOrientation = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = true;
        }

        importer.clipAnimations = clips;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<AnimationClip>()
            .First(c => !c.name.StartsWith("__preview__"));
    }

    private static AnimatorController BuildController(AnimationClip idle, AnimationClip walk, AnimationClip push, AnimationClip kick)
    {
        AssetDatabase.DeleteAsset(ControllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("AnimSpeed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Pushing", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Kick", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState idleState = machine.AddState("Idle");
        idleState.motion = idle;
        AnimatorState walkState = machine.AddState("Walk");
        walkState.motion = walk;
        walkState.speedParameterActive = true;
        walkState.speedParameter = "AnimSpeed";
        AnimatorState pushState = machine.AddState("Push");
        pushState.motion = push;
        AnimatorState kickState = machine.AddState("Kick");
        kickState.motion = kick;
        machine.defaultState = idleState;

        AddTransition(idleState, walkState, AnimatorConditionMode.Greater, "Speed", 0.1f);
        AddTransition(walkState, idleState, AnimatorConditionMode.Less, "Speed", 0.1f);
        AddTransition(walkState, pushState, AnimatorConditionMode.If, "Pushing", 0f);
        AddTransition(idleState, pushState, AnimatorConditionMode.If, "Pushing", 0f);
        AddTransition(pushState, walkState, AnimatorConditionMode.IfNot, "Pushing", 0f);

        AnimatorStateTransition toKick = machine.AddAnyStateTransition(kickState);
        toKick.AddCondition(AnimatorConditionMode.If, 0f, "Kick");
        toKick.duration = 0.1f;
        toKick.canTransitionToSelf = false;

        AnimatorStateTransition kickDone = kickState.AddTransition(idleState);
        kickDone.hasExitTime = true;
        kickDone.exitTime = 0.9f;
        kickDone.duration = 0.15f;

        AssetDatabase.SaveAssets();
        return controller;
    }

    private static void AddTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, string parameter, float threshold)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.duration = 0.15f;
        transition.AddCondition(mode, threshold, parameter);
    }

    private static void AttachToPlayer(AnimatorController controller)
    {
        GameObject player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.LogError("Player object not found in the open scene.");
            return;
        }

        Transform oldModel = player.transform.Find("PaladinModel");
        if (oldModel != null) Object.DestroyImmediate(oldModel.gameObject);
        Transform visor = player.transform.Find("Visor");
        if (visor != null) Object.DestroyImmediate(visor.gameObject);

        var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Paladin_Idle.fbx");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, player.transform);
        model.name = "PaladinModel";
        model.transform.localPosition = new Vector3(0f, -1f, 0f);
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        Animator animator = model.GetComponent<Animator>();
        if (animator == null) animator = model.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        MeshRenderer capsuleRenderer = player.GetComponent<MeshRenderer>();
        if (capsuleRenderer != null) capsuleRenderer.enabled = false;

        PlayerAnimator playerAnimator = player.GetComponent<PlayerAnimator>();
        if (playerAnimator == null) playerAnimator = player.AddComponent<PlayerAnimator>();
        var animatorSettings = new SerializedObject(playerAnimator);
        animatorSettings.FindProperty("animator").objectReferenceValue = animator;
        animatorSettings.FindProperty("body").objectReferenceValue = player.GetComponent<Rigidbody>();
        animatorSettings.ApplyModifiedProperties();

        KeyKick keyKick = player.GetComponent<KeyKick>();
        if (keyKick != null)
        {
            var kickSettings = new SerializedObject(keyKick);
            kickSettings.FindProperty("playerAnimator").objectReferenceValue = playerAnimator;
            kickSettings.ApplyModifiedProperties();
        }

        EditorSceneManager.MarkSceneDirty(player.scene);
        EditorSceneManager.SaveScene(player.scene);
    }
}
