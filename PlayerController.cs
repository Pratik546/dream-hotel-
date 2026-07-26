using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    // Animator setup:
    // Idle -> Run: Speed > 0.1 AND IsCarrying == false, Has Exit Time OFF
    // Run -> CarryRun: IsCarrying == true, Has Exit Time OFF
    // CarryRun -> Run: IsCarrying == false, Has Exit Time OFF
    // Idle -> CarryRun: Speed > 0.1 AND IsCarrying == true, Has Exit Time OFF
    public Joystick joystick;
    public Animator animator;
    public PlayerUpgradeStats upgradeStats;

    public float moveSpeed = 5f;
    public float rotationSpeed = 15f;
    [SerializeField] private float inputDeadZone = 0.12f;
    [SerializeField] private float moveSmoothTime = 0.08f;
    [SerializeField] private float animationDampTime = 0.1f;
    [SerializeField] private bool forceCarryRunState = true;
    public bool isCarrying;
    public bool canMove = true;

    private CharacterController controller;
    private Vector3 currentMove;
    private Vector3 moveVelocity;
    private bool lastLoggedIsCarrying;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (joystick == null)
            joystick = FindFirstObjectByType<Joystick>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        lastLoggedIsCarrying = isCarrying;

        // Automatically ensure MoneyCollector is attached to the player
        if (GetComponent<DreamHotel.MoneyStackSystem.MoneyCollector>() == null)
        {
            gameObject.AddComponent<DreamHotel.MoneyStackSystem.MoneyCollector>();
        }
    }

    private void Update()
    {
        if (!canMove)
        {
            currentMove = Vector3.SmoothDamp(currentMove, Vector3.zero, ref moveVelocity, moveSmoothTime);
            UpdateAnimator(0f);
            return;
        }

        float speed = upgradeStats != null ? upgradeStats.moveSpeed : moveSpeed;

        Vector3 rawInput = joystick != null
            ? new Vector3(joystick.Horizontal, 0f, joystick.Vertical)
            : new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));

        Vector3 targetMove = rawInput.magnitude > inputDeadZone
            ? Vector3.ClampMagnitude(rawInput, 1f)
            : Vector3.zero;

        currentMove = Vector3.SmoothDamp(
            currentMove,
            targetMove,
            ref moveVelocity,
            moveSmoothTime
        );

        controller.Move(currentMove * speed * Time.deltaTime);

        if (currentMove.sqrMagnitude > 0.01f)
        {
            Quaternion targetRot = Quaternion.LookRotation(currentMove);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRot,
                rotationSpeed * Time.deltaTime
            );
        }

        UpdateAnimator(currentMove.magnitude);
    }

    public void Celebrate()
    {
        animator?.SetTrigger("Celebrate");
    }

    public void SetCarrying(bool carrying)
    {
        isCarrying = carrying;

        if (animator != null)
            animator.SetBool("IsCarrying", isCarrying);
    }

    private void UpdateAnimator(float speedAmount)
    {
        if (animator == null) return;

        animator.SetFloat("Speed", Mathf.Clamp01(speedAmount), animationDampTime, Time.deltaTime);
        animator.SetBool("IsCarrying", isCarrying);
        ForceCorrectRunState(speedAmount);

        if (lastLoggedIsCarrying != isCarrying)
        {
            lastLoggedIsCarrying = isCarrying;
            Debug.Log($"[PlayerController] IsCarrying = {isCarrying.ToString().ToLowerInvariant()}", this);
        }
    }

    private void ForceCorrectRunState(float speedAmount)
    {
        if (!forceCarryRunState)
            return;

        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);

        bool moving = speedAmount > 0.1f;
        string targetState = moving 
            ? (isCarrying ? "run with things" : "run") 
            : (isCarrying ? "carry idle" : "idle");

        // If we are celebrating, let it play to completion.
        if (state.IsName("victory"))
        {
            if (state.normalizedTime < 1.0f || animator.IsInTransition(0))
                return;
        }

        // If we are already in the target state, do nothing.
        if (state.IsName(targetState))
            return;

        // If we are currently transitioning to something, do nothing.
        if (animator.IsInTransition(0))
            return;

        // Crossfade to the target state.
        animator.CrossFade(targetState, 0.05f);
    }
}
