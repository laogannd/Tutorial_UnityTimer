using UnityEngine.Events;

namespace VRTimer
{
    // 计时流程事件 - 用于 Inspector 可视化连线
    [System.Serializable] public class TimerFloatEvent : UnityEvent<float> { }
    [System.Serializable] public class TimerIntEvent : UnityEvent<int> { }
    [System.Serializable] public class TimerStateEvent : UnityEvent<TimerState> { }
}
