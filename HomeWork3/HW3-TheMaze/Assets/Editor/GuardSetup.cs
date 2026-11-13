using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// One-off editor tool: makes the Mixamo Castle Guard humanoid, reuses the Paladin idle/walk clips
// on it and attaches the model to Guard1 in the open scene.
public static class GuardSetup
{
    private const string Folder = "Assets/Characters/CastleGuard/";
    private const string ModelPath = Folder + "CastleGuard01.fbx";
    private const string ControllerPath = Folder + "GuardAnimator.controller";

    [MenuItem("Tools/Setup Castle Guard")]
    public static void Run()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = false;
        importer.SaveAndReimport();

        if (!AssetDatabase.IsValidFolder(Folder + "Textures")) AssetDatabase.CreateFolder("Assets/Characters/CastleGuard", "Textures");
        importer.ExtractTextures(Folder + "Textures");
        AssetDatabase.Refresh();
        importer.SaveAndReimport();

        AnimationClip idle = LoadClip("Assets/Characters/Paladin/Paladin_Idle.fbx");
        AnimationClip walk = LoadClip("Assets/Characters/Paladin/Paladin_Walk.fbx");
        AnimatorController controller = BuildController(idle, walk);
        AttachToGuard(controller);
        Debug.Log("Castle guard setup finished.");
    }

    private static AnimationClip LoadClip(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<AnimationClip>()
            .First(c => !c.name.StartsWith("__preview__"));
    }

    private static AnimatorController BuildController(AnimationClip idle, AnimationClip walk)
    {
        AssetDatabase.DeleteAsset(ControllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("AnimSpeed", AnimatorControllerParameterType.Float);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState idleState = machine.AddState("Idle");
        idleState.motion = idle;
        AnimatorState walkState = machine.AddState("Walk");
        walkState.motion = walk;
        walkState.speedParameterActive = true;
        walkState.speedParameter = "AnimSpeed";
        machine.defaultState = idleState;

        AnimatorStateTransition toWalk = idleState.AddTransition(walkState);
        toWalk.hasExitTime = false;
        toWalk.duration = 0.15f;
        toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

        AnimatorStateTransition toIdle = walkState.AddTransition(idleState);
        toIdle.hasExitTime = false;
        toIdle.duration = 0.15f;
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        AssetDatabase.SaveAssets();
        return controller;
    }

    private static void AttachToGuard(AnimatorController controller)
    {
        GameObject guard = GameObject.Find("Guard1");
        if (guard == null)
        {
            Debug.LogError("Guard1 object not found in the open scene.");
            return;
        }

        Transform oldModel = guard.transform.Find("GuardModel");
        if (oldModel != null) Object.DestroyImmediate(oldModel.gameObject);
        Transform eyes = guard.transform.Find("Eyes");
        if (eyes != null) Object.DestroyImmediate(eyes.gameObject);

        var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, guard.transform);
        model.name = "GuardModel";
        model.transform.localPosition = new Vector3(0f, -1f, 0f);
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        Animator animator = model.GetComponent<Animator>();
        if (animator == null) animator = model.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        MeshRenderer capsuleRenderer = guard.GetComponent<MeshRenderer>();
        if (capsuleRenderer != null) capsuleRenderer.enabled = false;

        GuardAnimator guardAnimator = guard.GetComponent<GuardAnimator>();
        if (guardAnimator == null) guardAnimator = guard.AddComponent<GuardAnimator>();
        var settings = new SerializedObject(guardAnimator);
        settings.FindProperty("animator").objectReferenceValue = animator;
        settings.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(guard.scene);
        EditorSceneManager.SaveScene(guard.scene);
    }
}
