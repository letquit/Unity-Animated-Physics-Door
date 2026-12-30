using System.Collections;
using UnityEngine;

public class DoorPhysicsSmooth : MonoBehaviour, IInteractable
{
    // HingeJoint 组件。门轴上的物理铰链，必须配 Rigidbody。
    [SerializeField] private HingeJoint hinge;

    [Header("Angles")]
    // 关门角度和开门角度，单位：度。
    // 同时用于 spring.targetPosition 和 limits.min/max，
    // 必须在 HingeJoint 的角度空间里。
    [SerializeField] private float closeAngle;
    [SerializeField] private float openAngle;

    // 开门/关门动画曲线。
    // 横轴时间，纵轴 0~1 进度。
    // 要求：第一个 key value=0，最后一个 key value=1，duration>0。
    [SerializeField] private AnimationCurve openCurve;
    [SerializeField] private AnimationCurve closeCurve;

    [Header("Latching")]
    // 锁扣阈值：门离 closeAngle 小于等于这个角度时锁扣。
    [SerializeField] private float latchAngleThreshold = 2.0f;

    [Header("Physics Influence")]
    // 0 = 动画强制推开玩家（高弹簧刚度）
    // 1 = 玩家可完全挡住门（默认弹簧刚度）
    [SerializeField, Range(0.0f, 1.0f)] private float physicsInfluence = 1.0f;

    // physicsInfluence=0 时弹簧刚度乘这个倍数。
    [SerializeField] private float maxSpringMultiplier = 50.0f;

    // HingeJoint 初始弹簧参数，Start 时缓存。
    // ApplyPhysicsInfluence 会基于它们缩放。
    private float defaultSpring;
    private float defaultDamper;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    // 开始开门时播放（仅当门处于锁扣状态）。
    [SerializeField] private AudioClip openSFX;
    // 门完全关闭/锁扣时播放。
    [SerializeField] private AudioClip closedSFX;

    // 弹簧目标角度的读写属性。
    // JointSpring 是 struct，必须取出、改字段、整体写回。
    private float springTarget
    {
        get => hinge.spring.targetPosition;
        set
        {
            JointSpring spring = hinge.spring;
            spring.targetPosition = value;
            hinge.spring = spring;
        }
    }

    // 是否已锁扣：limits.max == closeAngle。
    // 锁扣时 SetJointLimits(closeAngle, closeAngle)，
    // 解锁时 SetJointLimits(closeAngle, openAngle)。
    // 浮点精确比较安全，因为 limits.max 是直接赋值的 closeAngle。
    // 前提：openAngle != closeAngle。
    private bool isLatched => hinge.limits.max == closeAngle;

    // 逻辑状态：目标是不是打开。
    private bool isOpen = false;

    // 动画当前目标角度（不是物理实际角度）。
    // 协程每帧更新它，并同步到 springTarget。
    private float currentAngle;

    // 当前动画协程句柄。
    private Coroutine animateCoroutine;

    void Start()
    {
        // 缓存 HingeJoint 初始弹簧参数。
        // 如果 defaultSpring=0，门不会动，必须在 Inspector 配置非 0。
        defaultSpring = hinge.spring.spring;
        defaultDamper = hinge.spring.damper;

        // 按 physicsInfluence 缩放弹簧刚度/阻尼。
        ApplyPhysicsInfluence();

        // 初始关闭并锁扣。
        isOpen = false;
        SetJointLimits(closeAngle, closeAngle);

        // 潜在问题：
        // 这里没有初始化 currentAngle 和 springTarget。
        // currentAngle 默认 0；如果 closeAngle != 0，
        // 第一次 Open 的 fromAngle=0，门会跳。
        // springTarget 默认是 HingeJoint 的初始 targetPosition（通常 0）；
        // 如果 closeAngle != 0，弹簧会拉向 0，但限位锁在 closeAngle，
        // 弹簧顶着限位，可能抖动。
        // 建议在 Start 里加：
        //   currentAngle = closeAngle;
        //   springTarget = closeAngle;
    }

    // 按 physicsInfluence 缩放弹簧刚度和阻尼。
    // physicsInfluence=0 → multi=maxSpringMultiplier（高刚度，强制推开玩家）
    // physicsInfluence=1 → multi=1（默认刚度，玩家可挡住）
    void ApplyPhysicsInfluence()
    {
        float multi = Mathf.Lerp(maxSpringMultiplier, 1.0f, physicsInfluence);

        JointSpring spring = hinge.spring;

        // 刚度线性缩放。
        spring.spring = defaultSpring * multi;

        // 阻尼按 sqrt(multi) 缩放，保持阻尼比 ζ = c/(2√(km)) 不变。
        // 这样高刚度时不会过度振荡。
        spring.damper = defaultDamper * Mathf.Sqrt(multi);

        hinge.spring = spring;
    }

    // 设置铰链角度限位。
    // JointLimits 是 struct，同样要整体写回。
    void SetJointLimits(float min, float max)
    {
        JointLimits limits = hinge.limits;
        limits.min = min;
        limits.max = max;
        hinge.limits = limits;
    }

    void Open()
    {
        isOpen = true;

        // 只有从锁扣状态开门才播放“解锁开门”声。
        // 必须在 SetJointLimits 之前判断，因为解锁后 isLatched 变 false。
        if (isLatched)
            PlaySound(openSFX);

        // 先放开限位，门才能转。
        SetJointLimits(closeAngle, openAngle);

        // 启动开门动画：曲线驱动 springTarget。
        BeginAnimate(openAngle, openCurve);
    }

    void Close()
    {
        isOpen = false;

        // 先放开限位（如果之前锁扣，这一步解锁）。
        SetJointLimits(closeAngle, openAngle);

        // 启动关门动画。
        BeginAnimate(closeAngle, closeCurve);
    }

    void FixedUpdate()
    {
        // 已锁扣或正在打开：不锁扣。
        // isOpen 排除防止开门途中经过 closeAngle 附近被误锁。
        if (isLatched || isOpen)
            return;

        // 当前铰链角度离 closeAngle 差多少度。
        // hinge.angle 是物理角度，比 Transform 可靠。
        float angleToClosed = Mathf.Abs(closeAngle - hinge.angle);

        // 进入阈值：锁扣并播放关门音效。
        if (angleToClosed <= latchAngleThreshold)
        {
            SetJointLimits(closeAngle, closeAngle);
            PlaySound(closedSFX);
        }
    }

    // 启动动画协程。
    // fromAngle 用 currentAngle（动画目标角度，不是物理实际角度）。
    void BeginAnimate(float targetAngle, AnimationCurve curve)
    {
        if (animateCoroutine != null)
            StopCoroutine(animateCoroutine);

        animateCoroutine = StartCoroutine(
            Animate(currentAngle, targetAngle, curve));
    }

    // 动画协程：曲线驱动 springTarget，不直接写 Transform。
    IEnumerator Animate(float fromAngle, float toAngle, AnimationCurve curve)
    {
        float t = 0.0f;

        // 曲线总时长 = 最后一个 key 的 time。
        // curve.length 是 key 数量，不是时长。
        float duration = curve.length > 0
            ? curve.keys[curve.length - 1].time
            : 0.0f;

        // 总弧长和剩余弧长，用于按比例缩放动画时长。
        float totalArc = Mathf.Abs(openAngle - closeAngle);
        float remainingArc = Mathf.Abs(toAngle - fromAngle);

        float distanceRatio = totalArc > 0.0f
            ? remainingArc / totalArc
            : 0.0f;

        // 实际动画时长 = 曲线时长 × 剩余比例。
        // 中途反向时不会用完整时长走一小段距离。
        float scaledDuration = duration * distanceRatio;

        // 用固定时间步推进，和物理同步。
        while (t < scaledDuration)
        {
            t = Mathf.MoveTowards(t, scaledDuration, Time.fixedDeltaTime);

            // 把实际时间映射回曲线时间，完整播放曲线形状。
            float curveTime = (t / scaledDuration) * duration;

            // 曲线采样得到进度，Lerp 得到当前动画目标角度。
            currentAngle = Mathf.Lerp(
                fromAngle, toAngle, curve.Evaluate(curveTime));

            // 关键：只改弹簧目标，不写 hinge.localRotation。
            // 物理系统会把门拉向这个目标；
            // 物理物体可以把门推离目标，但弹簧会继续拉。
            springTarget = currentAngle;

            // 等下一个物理帧，保证和 FixedUpdate 同步。
            yield return new WaitForFixedUpdate();
        }

        // 曲线结束，目标对齐端点。
        // 如果曲线最后一个 key 的 value 不是 1，
        // 最后一帧 springTarget 是 Lerp 值，这里会跳到 toAngle。
        // 所以曲线最后一个 key 应为 1。
        currentAngle = toAngle;
        springTarget = toAngle;
    }

    // 交互接口：根据 isOpen 取反。
    public void Interact(InteractionData data)
    {
        if (isOpen)
            Close();
        else
            Open();
    }

    // 播放一次性音效。audioSource 或 clip 为空时跳过。
    void PlaySound(AudioClip sound)
    {
        if (!audioSource || !sound)
            return;

        audioSource.PlayOneShot(sound);
    }
}