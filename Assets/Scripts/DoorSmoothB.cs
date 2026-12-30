using UnityEngine;
using System.Collections;   // IEnumerator 需要

public class DoorSmoothB : MonoBehaviour, IInteractable
{
    // 门轴 Transform，门模型挂它下面。
    [SerializeField] private Transform hinge;

    // 本地旋转轴。默认绕 Y 轴水平转门。
    [SerializeField] private Vector3 axis = Vector3.up;

    // 关门角度和开门角度，单位：度。
    [SerializeField] private float closeAngle;
    [SerializeField] private float openAngle;

    // 开门/关门动画曲线。
    // 横轴是时间（秒），纵轴是 0~1 的进度。
    // 要求：第一个 key 的 value 通常为 0，最后一个 key 的 value 通常为 1。
    [SerializeField] private AnimationCurve openCurve;
    [SerializeField] private AnimationCurve closeCurve;

    // 逻辑状态：目标是不是打开。
    // 不表示门是否已经转到位。
    private bool isOpen = false;

    // 当前动画协程句柄。
    // 反向时先 StopCoroutine，再启动新协程。
    private Coroutine animateCoroutine;

    // 门当前实际角度（逻辑上的，不是从 Transform 反推）。
    // 这是修复“中途反向跳变”的关键：
    // Open/Close 用 currentAngle 作为 fromAngle。
    private float currentAngle;

    void Start()
    {
        // 初始关闭。
        currentAngle = closeAngle;
        hinge.localRotation = Quaternion.AngleAxis(currentAngle, axis);
    }

    void Open()
    {
        isOpen = true;

        // 停掉上一个动画（可能是关门动画或没跑完的开门动画）。
        if (animateCoroutine != null)
            StopCoroutine(animateCoroutine);

        // 从当前实际角度 currentAngle 出发，目标是 openAngle。
        // 因为 fromAngle 是当前角度，反向时不会跳到 closeAngle。
        animateCoroutine = StartCoroutine(
            Animate(currentAngle, openAngle, openCurve));
    }

    void Close()
    {
        isOpen = false;

        if (animateCoroutine != null)
            StopCoroutine(animateCoroutine);

        // 从当前实际角度出发，目标是 closeAngle。
        animateCoroutine = StartCoroutine(
            Animate(currentAngle, closeAngle, closeCurve));
    }

    // 动画协程。
    // fromAngle：起始角度（当前实际角度）
    // toAngle：目标角度
    // curve：进度曲线
    IEnumerator Animate(float fromAngle, float toAngle, AnimationCurve curve)
    {
        // t 是“实际动画时间”，从 0 开始。
        float t = 0.0f;

        // duration 是曲线总时长，取最后一个关键帧的时间。
        // curve.length 是 key 的数量，不是时长。
        // 曲线为空时 duration = 0。
        float duration = curve.length > 0
            ? curve.keys[curve.length - 1].time
            : 0.0f;

        // 总弧长：开门角和关门角之间的角度差。
        float totalArc = Mathf.Abs(openAngle - closeAngle);

        // 剩余弧长：从当前角度到目标角度的角度差。
        float remainingArc = Mathf.Abs(toAngle - fromAngle);

        // 剩余比例：剩余弧长 / 总弧长。
        // 完整开关门时 remainingArc == totalArc，ratio = 1。
        // 中途反向时 ratio < 1，动画时长按比例缩短。
        // totalArc 为 0 时避免除零，ratio = 0。
        float distanceRatio = totalArc > 0.0f
            ? remainingArc / totalArc
            : 0.0f;

        // 实际动画时长 = 曲线总时长 × 剩余比例。
        // 这样从中途反向时，不会用完整时长去走一小段距离。
        float scaledDuration = duration * distanceRatio;

        // 按实际时间推进，直到 t 到达 scaledDuration。
        while (t < scaledDuration)
        {
            // 每帧最多增加 Time.deltaTime，保证不超过 scaledDuration。
            t = Mathf.MoveTowards(t, scaledDuration, Time.deltaTime);

            // 把实际时间 t 映射回曲线时间：
            // t 从 0 → scaledDuration 映射到 curveTime 从 0 → duration。
            // 这样曲线形状完整播放，但总时长被压缩到 scaledDuration。
            float curveTime = (t / scaledDuration) * duration;

            // 采样曲线得到进度（通常 0~1），再 Lerp 角度。
            currentAngle = Mathf.Lerp(
                fromAngle, toAngle, curve.Evaluate(curveTime));

            // 绕本地轴旋转到当前角度。
            hinge.localRotation = Quaternion.AngleAxis(currentAngle, axis);

            yield return null;
        }

        // 循环结束后对齐目标角度，避免浮点误差累积。
        //
        // 注意：这里只更新了 currentAngle，没有再次设置 hinge.localRotation。
        // 如果曲线最后一个 key 的 value 不是 1，
        // 最后一帧 hinge 的角度是 Lerp(from, to, lastValue)，不等于 to；
        // 而 currentAngle 被设成 to，状态不一致。
        // 所以曲线最后一个 key 的 value 应为 1。
        currentAngle = toAngle;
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