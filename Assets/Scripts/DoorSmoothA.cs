using System.Collections;
using UnityEngine;

// IInteractable / InteractionData 是项目自定义交互接口。
public class DoorSmoothA : MonoBehaviour, IInteractable
{
    // 门轴 Transform，门模型挂它下面。
    [SerializeField] private Transform hinge;

    // 本地旋转轴。默认绕 Y 轴水平转门。
    [SerializeField] private Vector3 axis = Vector3.up;

    // 关门角度和开门角度，单位：度。
    [SerializeField] private float closeAngle;
    [SerializeField] private float openAngle;

    // 开门/关门动画曲线。
    // 曲线横轴是时间（秒），纵轴是 0~1 的进度。
    // 在 Inspector 里编辑：第一个 key 通常在 time=0, value=0；
    // 最后一个 key 的 time 就是动画时长，value 通常为 1。
    [SerializeField] private AnimationCurve openCurve;
    [SerializeField] private AnimationCurve closeCurve;

    // 逻辑状态：目标是不是打开。
    // 不表示门是否已经转到位。
    private bool isOpen = false;

    // 当前正在运行的动画协程。
    // 反向时先 StopCoroutine 再启动新的，保证同一时间只有一个动画。
    private Coroutine animateCoroutine;

    void Start()
    {
        // 初始直接设到关闭角度，不做过渡。
        hinge.localRotation = Quaternion.AngleAxis(closeAngle, axis);
    }

    void Open()
    {
        isOpen = true;

        // 停掉上一个动画（可能是关门动画或没跑完的开门动画）。
        if (animateCoroutine != null)
            StopCoroutine(animateCoroutine);

        // 启动开门动画。
        //
        // 注意：这里 fromAngle 传的是 closeAngle，不是门当前角度。
        // 如果门开到一半被反向，会从 closeAngle 重新开始，产生跳变。
        // 这是本版本的核心问题，修复见下文。
        animateCoroutine = StartCoroutine(
            Animate(closeAngle, openAngle, openCurve));
    }

    void Close()
    {
        isOpen = false;

        if (animateCoroutine != null)
            StopCoroutine(animateCoroutine);

        // 同理：fromAngle 硬编码为 openAngle。
        animateCoroutine = StartCoroutine(
            Animate(openAngle, closeAngle, closeCurve));
    }

    // 动画协程。
    // fromAngle：起始角度
    // toAngle：目标角度
    // curve：进度曲线，Evaluate(t) 返回 0~1 的进度
    IEnumerator Animate(float fromAngle, float toAngle, AnimationCurve curve)
    {
        // t 是曲线时间，从 0 开始。
        float t = 0.0f;

        // duration = 曲线最后一个关键帧的时间。
        // curve.length 是关键帧数量，不是时间长度。
        // 如果曲线为空（0 个 key），duration = 0，while 不执行，门不动。
        float duration = curve.length > 0
            ? curve.keys[curve.length - 1].time
            : 0.0f;

        // 按时间推进，直到 t 到达 duration。
        while (t < duration)
        {
            // MoveTowards：t 向 duration 靠近，每帧最多增加 Time.deltaTime。
            // 用 MoveTowards 而不是 t += dt，保证最后一帧不会超过 duration。
            t = Mathf.MoveTowards(t, duration, Time.deltaTime);

            // curve.Evaluate(t) 返回曲线在时间 t 的进度值（通常 0~1）。
            // Lerp(fromAngle, toAngle, progress) 得到当前角度。
            float angle = Mathf.Lerp(fromAngle, toAngle, curve.Evaluate(t));

            // 绕本地轴 axis 转 angle 度。
            // 注意：这里设的是绝对角度（相对父级），不是相对起始的增量。
            hinge.localRotation = Quaternion.AngleAxis(angle, axis);

            // 等一帧，下一帧继续。
            yield return null;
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