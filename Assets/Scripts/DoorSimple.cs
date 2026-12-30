using UnityEngine;

// IInteractable 是项目自定义的交互接口，
// InteractionData 是交互数据（谁交互、从哪里交互等）。
// 这里只依赖接口，不依赖具体交互系统。
public class DoorSimple : MonoBehaviour, IInteractable
{
    // 门轴 Transform。门模型挂在这个 Transform 下面，
    // 旋转 hinge 就绕门轴转门。
    [SerializeField] private Transform hinge;

    [Header("Angles")]
    // 本地旋转轴。默认绕 Y 轴，即水平转门。
    // 如果是上下开的门，可以改成 Vector3.right。
    [SerializeField] private Vector3 axis = Vector3.up;

    // 开门角度和关门角度，单位：度。
    // 开门角度可以是正也可以是负，取决于门的朝向。
    [SerializeField] private float openAngle;
    [SerializeField] private float closeAngle;

    [Header("Speeds")]
    // 开门/关门角速度，单位：度/秒。
    // RotateTowards 的第三个参数是“本帧最多转多少度”，
    // 所以这里乘 Time.deltaTime 后就是每帧的角度增量。
    [SerializeField] private float openSpeed = 1.0f;
    [SerializeField] private float closeSpeed = 1.0f;

    // 当前是否处于“打开”逻辑状态。
    // 它只表示目标状态，不表示门是否已经转到位。
    private bool isOpen = false;

    // 当前目标角度和速度。
    // Open/Close 时写入，Update 每帧读取。
    private float targetAngle;
    private float targetSpeed;

    void Start()
    {
        // 初始为关闭状态。
        targetAngle = closeAngle;
        targetSpeed = closeSpeed;

        // 直接把门轴设到关闭角度，不做过渡。
        // 注意：这里是 localRotation，相对于父级。
        hinge.localRotation = Quaternion.AngleAxis(closeAngle, axis);
    }

    // 打开门：设置目标角度和速度。
    // 私有方法，只由 Interact 调用。
    void Open()
    {
        isOpen = true;
        targetAngle = openAngle;
        targetSpeed = openSpeed;
    }

    // 关门：设置目标角度和速度。
    void Close()
    {
        isOpen = false;
        targetAngle = closeAngle;
        targetSpeed = closeSpeed;
    }

    void Update()
    {
        // 如果已经在目标角度，就不再旋转。
        //
        // 注意：这行比较不可靠。
        // localEulerAngles 是欧拉角，范围 0~360，
        // 而 axis * targetAngle 是“轴 × 角度”的向量表示。
        // 当角度为负或超过 180 时，两者通常不相等，
        // 导致每帧都执行 RotateTowards（虽然到位后不会动，但浪费计算）。
        // 更稳妥的写法见下文“关键点”。
        if (hinge.localEulerAngles == axis * targetAngle)
            return;

        // 目标旋转：绕本地轴 axis 转 targetAngle 度。
        Quaternion targetRot = Quaternion.AngleAxis(targetAngle, axis);

        // 从当前旋转向目标旋转转，每帧最多转 targetSpeed * dt 度。
        // RotateTowards 是“恒定角速度”插值，
        // 不会像 Lerp 那样越接近目标越慢。
        //
        // 中途反向时：当前角度是新的起点，目标角度变了，
        // RotateTowards 会从当前角度继续转，不会跳变。
        // 但速度会立刻从 openSpeed 切到 closeSpeed，没有平滑过渡。
        hinge.localRotation = Quaternion.RotateTowards(
            hinge.localRotation,
            targetRot,
            targetSpeed * Time.deltaTime
        );
    }

    // 交互接口实现。
    // 交互系统调用 Interact 时，根据 isOpen 取反：
    // 开着就关，关着就开。
    public void Interact(InteractionData data)
    {
        if (isOpen)
            Close();
        else
            Open();
    }
}