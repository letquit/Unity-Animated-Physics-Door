using UnityEngine;

// IInteractable / InteractionData 是项目自定义交互接口。
public class DoorPhysics : MonoBehaviour, IInteractable
{
    // HingeJoint 组件。门轴上的物理铰链。
    // 它必须挂在一个带 Rigidbody 的 GameObject 上，
    // 或者通过 connectedBody 连接到另一个 Rigidbody。
    [SerializeField] private HingeJoint hinge;

    [Header("Angles")]
    // 关门角度和开门角度，单位：度。
    // 这两个值直接写入 JointSpring.targetPosition，
    // 是相对 HingeJoint 初始配置的角度。
    [SerializeField] private float closeAngle;
    [SerializeField] private float openAngle;

    // 弹簧目标角度的读写属性。
    //
    // JointSpring 是 struct（值类型），
    // hinge.spring 返回的是副本，不能直接改 hinge.spring.targetPosition。
    // 必须先取出来、改字段、再整体写回。
    private float springTarget
    {
        get => hinge.spring.targetPosition;
        set
        {
            JointSpring spring = hinge.spring;   // 取出当前弹簧配置
            spring.targetPosition = value;       // 改目标角度
            hinge.spring = spring;               // 整体写回
        }
    }

    // 逻辑状态：目标是不是打开。
    // 不表示门是否已经转到位。
    private bool isOpen = false;

    void Start()
    {
        // 初始关闭：把弹簧目标设为 closeAngle。
        // 物理系统会从当前角度向 closeAngle 施加弹簧力。
        Close();
    }

    void Open()
    {
        isOpen = true;

        // 只改弹簧目标，不直接改 Transform。
        // 物理系统每帧施加力矩，把门推向 openAngle。
        springTarget = openAngle;
    }

    void Close()
    {
        isOpen = false;

        // 只改弹簧目标，物理系统负责关门。
        springTarget = closeAngle;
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