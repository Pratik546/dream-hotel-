using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class CustomerAnimatorSetup
{
    private const string ControllerPath = "Assets/customer/CustomerAnimator.controller";
    private const string IdleClipPath = "Assets/Hyper Casual Characters/Animations/root_idle_bot_remap.anim";
    private const string WalkClipPath = "Assets/Hyper Casual Characters/Animations/root_walk_bot_remap.anim";
    private const string SitClipPath = "Assets/Hyper Casual Characters/Animations/root_sit_remap.anim";
    private const string RigFbxPath = "Assets/Hyper Casual Characters/Base Mesh/stickman_1 1.fbx";
    private const string CustomerPrefabPath = "Assets/stickman_1 1.prefab";

    [MenuItem("Dream Hotel/Setup/Build Customer Animator Controller")]
    public static void BuildController()
    {
        AnimationClip idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(IdleClipPath);
        AnimationClip walkClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(WalkClipPath);
        AnimationClip sitClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(SitClipPath);

        if (idleClip == null || walkClip == null || sitClip == null)
        {
            Debug.LogError("[CustomerAnimatorSetup] Missing a source clip. Expected:\n" +
                $"{IdleClipPath}\n{WalkClipPath}\n{SitClipPath}");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            AssetDatabase.DeleteAsset(ControllerPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Eating", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Sit", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Leave", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine root = controller.layers[0].stateMachine;

        AnimatorState idle = root.AddState("Idle", new Vector3(280, 60, 0));
        idle.motion = idleClip;
        root.defaultState = idle;

        AnimatorState walk = root.AddState("Walk", new Vector3(280, 160, 0));
        walk.motion = walkClip;

        AnimatorState sit = root.AddState("Sit", new Vector3(280, 260, 0));
        sit.motion = sitClip;

        AnimatorState eating = root.AddState("Eating", new Vector3(280, 360, 0));
        eating.motion = sitClip; // No dedicated Eat clip in the project; reuse Sit (looped) per design decision.

        const float blend = 0.15f;

        AnimatorStateTransition idleToWalk = idle.AddTransition(walk);
        idleToWalk.hasExitTime = false;
        idleToWalk.duration = blend;
        idleToWalk.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");

        AnimatorStateTransition walkToIdle = walk.AddTransition(idle);
        walkToIdle.hasExitTime = false;
        walkToIdle.duration = blend;
        walkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsMoving");

        AnimatorStateTransition walkToSit = walk.AddTransition(sit);
        walkToSit.hasExitTime = false;
        walkToSit.duration = blend;
        walkToSit.AddCondition(AnimatorConditionMode.If, 0, "Sit");

        AnimatorStateTransition sitToEating = sit.AddTransition(eating);
        sitToEating.hasExitTime = false;
        sitToEating.duration = 0.1f;
        sitToEating.AddCondition(AnimatorConditionMode.If, 0, "Eating");

        AnimatorStateTransition eatingToWalk = eating.AddTransition(walk);
        eatingToWalk.hasExitTime = false;
        eatingToWalk.duration = blend;
        eatingToWalk.AddCondition(AnimatorConditionMode.If, 0, "Leave");

        // Safety net: if Leave fires before Eating ever became true, don't get stuck in Sit.
        AnimatorStateTransition sitToWalk = sit.AddTransition(walk);
        sitToWalk.hasExitTime = false;
        sitToWalk.duration = blend;
        sitToWalk.AddCondition(AnimatorConditionMode.If, 0, "Leave");

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();

        Debug.Log($"[CustomerAnimatorSetup] Built {ControllerPath} (Idle/Walk/Sit/Eating, params: IsMoving/Eating/Sit/Leave).");

        AssignToCustomerPrefab(controller);
    }

    private static void AssignToCustomerPrefab(AnimatorController controller)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CustomerPrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning($"[CustomerAnimatorSetup] Could not find {CustomerPrefabPath} — assign the controller manually.");
            return;
        }

        Animator animator = prefab.GetComponentInChildren<Animator>(true);
        if (animator == null)
        {
            Debug.LogWarning($"[CustomerAnimatorSetup] No Animator found under {CustomerPrefabPath} — add one and assign manually.");
            return;
        }

        animator.runtimeAnimatorController = controller;

        if (animator.avatar == null)
        {
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(RigFbxPath).OfType<Avatar>().FirstOrDefault();
            if (avatar != null)
            {
                animator.avatar = avatar;
                Debug.Log($"[CustomerAnimatorSetup] Assigned Avatar '{avatar.name}' from {RigFbxPath}.");
            }
            else
            {
                Debug.LogWarning($"[CustomerAnimatorSetup] No Avatar found in {RigFbxPath} — assign one manually or the rig will not animate.");
            }
        }

        var customerAI = prefab.GetComponentInChildren<CustomerAI>(true);
        if (customerAI != null && customerAI.animator == null)
        {
            customerAI.animator = animator;
            Debug.Log("[CustomerAnimatorSetup] Wired CustomerAI.animator on the prefab.");
        }

        EditorUtility.SetDirty(animator);
        if (customerAI != null) EditorUtility.SetDirty(customerAI);
        EditorUtility.SetDirty(prefab);
        AssetDatabase.SaveAssets();

        Debug.Log($"[CustomerAnimatorSetup] Done. {CustomerPrefabPath} now uses CustomerAnimator.controller.");
    }
}
