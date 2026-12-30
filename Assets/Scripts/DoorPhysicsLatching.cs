using UnityEngine;

public class DoorPhysicsLatching : MonoBehaviour, IInteractable
{
    // HingeJoint 组件。门轴上的物理铰链，必须配 Rigidbody。
    [SerializeField] private HingeJoint hinge;

    [Header("Angles")]
    // 关门角度和开门角度，单位：度。
    // 这两个值同时用于 spring.targetPosition 和 limits.min/max，
    // 所以它们必须在同一个角度坐标系里（相对 HingeJoint 的 rest 角度）。
    [SerializeField] private float closeAngle;
    [SerializeField] private float openAngle;

    [Header("Latching")]
    // 锁扣阈值：门离 closeAngle 小于等于这个角度时触发锁扣。
    // 单位：度。默认 2 度。
    [SerializeField] private float latchAngleThreshold = 2.0f;

    // 弹簧目标角度的读写属性。
    // JointSpring 是 struct，hinge.spring 返回副本，
    // 必须先取出、改字段、再整体写回。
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

    // 是否已经锁扣。
    // 判断依据：limits.max 等于 closeAngle。
    // 因为锁扣时 SetJointLimits(closeAngle, closeAngle) 把 max 设成 closeAngle，
    // 而未锁扣时 SetJointLimits(closeAngle, openAngle) 把 max 设成 openAngle。
    // 直接比较 float 在这里是安全的，因为 limits.max 就是 closeAngle 这个 float 值本身，
    // 没有经过计算，是精确赋值。
    private bool isLatched => hinge.limits.max == closeAngle;

    // 逻辑状态：目标是不是打开。
    private bool isOpen = false;

    void Start()
    {
        // 初始关闭：放开限位到 [closeAngle, openAngle]，弹簧目标设为 closeAngle。
        Close();
    }

    // 设置铰链角度限位。
    // JointLimits 也是 struct，同样要整体写回。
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

        // 先放开限位：如果之前被锁扣了，limits 是 [closeAngle, closeAngle]，
        // 这里恢复成 [closeAngle, openAngle]，门才能转。
        SetJointLimits(closeAngle, openAngle);

        // 再设弹簧目标为开门角度，物理系统把门推向 openAngle。
        springTarget = openAngle;
    }

    void Close()
    {
        isOpen = false;

        // 同样先放开限位。如果门已经在锁扣状态，这一步会解锁；
        // 然后 springTarget 设为 closeAngle，门会保持关闭位置；
        // 下一帧 FixedUpdate 会重新触发锁扣。
        SetJointLimits(closeAngle, openAngle);
        springTarget = closeAngle;
    }

    void FixedUpdate()
    {
        // 已锁扣：不需要再检查。
        // 门正在打开：不锁扣（防止开门途中角度经过 closeAngle 附近被误锁）。
        if (isLatched || isOpen)
            return;

        // 当前铰链角度离 closeAngle 差多少度。
        // hinge.angle 是 HingeJoint 的当前角度（相对 rest 配置），
        // 比 transform.localEulerAngles 更可靠，不受父级旋转影响。
        float angleToClosed = Mathf.Abs(closeAngle - hinge.angle);

        // 进入锁扣阈值：把限位收窄到 [closeAngle, closeAngle]，
        // 物理上把门钉死在关闭位置。
        if (angleToClosed <= latchAngleThreshold)
        {
            SetJointLimits(closeAngle, closeAngle);
        }
    }

    // 交互接口：根据 isOpen 取反。
    public void Interact(InteractionData data)
    {
        if (isOpen)
            Close();
        else
            Open();
    }
}