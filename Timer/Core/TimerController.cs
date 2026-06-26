using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Events;

#if ODIN_INSPECTOR
using Sirenix.OdinInspector;
#endif

namespace VRTimer
{
    // 计时器核心:支持正计时/倒计时,可暂停协程驱动,C# event + UnityEvent 双层回调,内置调试
    // 挂在场景物体上即可工作;TimerDisplay/TimerAudio 订阅本组件实现显示与音频
    [AddComponentMenu("VRTimer/Timer Controller")]
    public class TimerController : MonoBehaviour
    {
        // 里程碑:剩余指定秒数时触发(倒计时按剩余,正计时按距目标的剩余)
        [Serializable]
        public class MilestoneEntry
        {
#if ODIN_INSPECTOR
            [LabelText("剩余秒数"), MinValue(0f)]
#endif
            public float RemainingSeconds;

#if ODIN_INSPECTOR
            [PropertySpace(4)]
#endif
            public UnityEvent Callback;

            // 运行期标记本轮是否已命中,避免重复触发
            [NonSerialized] public bool Fired;
        }

#if ODIN_INSPECTOR
        [TitleGroup("计时配置")]
        [LabelText("计时模式")]
#endif
        [SerializeField] private TimerMode _mode = TimerMode.CountDown;

#if ODIN_INSPECTOR
        [TitleGroup("计时配置")]
        [LabelText("时长(秒)"), SuffixLabel("秒", overlay: true), MinValue(0f)]
        [Tooltip("倒计时的总时长 / 正计时的目标时长")]
#endif
        [SerializeField] private float _duration = 60f;

#if ODIN_INSPECTOR
        [TitleGroup("计时配置")]
        [LabelText("启动时自动开始")]
#endif
        [SerializeField] private bool _playOnStart = true;

#if ODIN_INSPECTOR
        [TitleGroup("滴答与里程碑")]
        [LabelText("启用每秒滴答")]
#endif
        [SerializeField] private bool _enableTick = true;

#if ODIN_INSPECTOR
        [TitleGroup("滴答与里程碑")]
        [LabelText("仅最后N秒滴答"), Tooltip("0 表示全程滴答;大于0则仅在剩余时间小于等于该值时触发滴答"), MinValue(0)]
        [ShowIf("_enableTick")]
#endif
        [SerializeField] private int _tickOnlyLastSeconds = 0;

#if ODIN_INSPECTOR
        [TitleGroup("滴答与里程碑")]
        [LabelText("里程碑节点"), ListDrawerSettings(ShowFoldout = true, DraggableItems = true)]
#endif
        [SerializeField] private List<MilestoneEntry> _milestones = new();

#if ODIN_INSPECTOR
        [FoldoutGroup("Inspector 回调")]
        [LabelText("开始")]
#endif
        [SerializeField] private UnityEvent _onStartedEvent;

#if ODIN_INSPECTOR
        [FoldoutGroup("Inspector 回调")]
        [LabelText("暂停")]
#endif
        [SerializeField] private UnityEvent _onPausedEvent;

#if ODIN_INSPECTOR
        [FoldoutGroup("Inspector 回调")]
        [LabelText("恢复")]
#endif
        [SerializeField] private UnityEvent _onResumedEvent;

#if ODIN_INSPECTOR
        [FoldoutGroup("Inspector 回调")]
        [LabelText("停止")]
#endif
        [SerializeField] private UnityEvent _onStoppedEvent;

#if ODIN_INSPECTOR
        [FoldoutGroup("Inspector 回调")]
        [LabelText("结束")]
#endif
        [SerializeField] private UnityEvent _onFinishedEvent;

#if ODIN_INSPECTOR
        [FoldoutGroup("Inspector 回调")]
        [LabelText("整秒变化")]
#endif
        [SerializeField] private TimerIntEvent _onSecondTickEvent;

#if ODIN_INSPECTOR
        [FoldoutGroup("Inspector 回调")]
        [LabelText("状态变化")]
#endif
        [SerializeField] private TimerStateEvent _onStateChangedEvent;

#if ODIN_INSPECTOR
        [TitleGroup("调试")]
        [LabelText("详细日志")]
#endif
        [SerializeField] private bool _verboseLog = false;

#if ODIN_INSPECTOR
        [TitleGroup("调试")]
        [LabelText("快进目标(剩余秒)"), MinValue(0f)]
#endif
        [SerializeField] private float _debugJumpTo = 5f;

        private TimerState _state = TimerState.Idle;
        private float _elapsed;
        private int _lastWholeSecond = -1;
        private Coroutine _routine;

        // C# event - 代码订阅
        public event Action<float> OnTimeChanged;   // 显示时间变化(每帧),传当前应显示的时间(秒)
        public event Action<int> OnSecondTick;       // 整秒变化(总是触发,供显示),传当前应显示的整秒
        public event Action<int> OnTick;             // 滴答(经开关与最后N秒门控后触发,供音频),传当前整秒
        public event Action<float> OnMilestone;      // 命中里程碑,传剩余秒
        public event Action OnStarted;
        public event Action OnPaused;
        public event Action OnResumed;
        public event Action OnStopped;
        public event Action OnFinished;
        public event Action<TimerState> OnStateChanged;

        public TimerMode Mode => _mode;
        public TimerState State => _state;
        public float Duration => _duration;
        public float ElapsedTime => _elapsed;

        // 倒计时返回剩余时间,正计时返回距目标的剩余时间
        public float RemainingTime => Mathf.Max(0f, _duration - _elapsed);

        // 当前应显示的时间:倒计时显示剩余,正计时显示已用
        public float DisplayTime => _mode == TimerMode.CountDown ? RemainingTime : _elapsed;

        public float Progress => _duration > 0f ? Mathf.Clamp01(_elapsed / _duration) : 0f;
        public bool IsPlaying => _state == TimerState.Running;
        public bool IsPaused => _state == TimerState.Paused;

        private void Start()
        {
            if (_playOnStart) Play();
        }

        // 开始计时,如果正在运行会重新开始
        public void Play()
        {
            StopRoutine();
            _elapsed = 0f;
            _lastWholeSecond = -1;
            ResetMilestones();
            SetState(TimerState.Running);
            _onStartedEvent?.Invoke();
            OnStarted?.Invoke();
            Log("Play");
            EmitTime();
            _routine = StartCoroutine(TickRoutine());
        }

        // 暂停计时
        public void Pause()
        {
            if (_state != TimerState.Running) return;
            SetState(TimerState.Paused);
            _onPausedEvent?.Invoke();
            OnPaused?.Invoke();
            Log("Pause");
        }

        // 恢复计时
        public void Resume()
        {
            if (_state != TimerState.Paused) return;
            SetState(TimerState.Running);
            _onResumedEvent?.Invoke();
            OnResumed?.Invoke();
            Log("Resume");
        }

        // 切换暂停/恢复
        public void TogglePause()
        {
            if (_state == TimerState.Paused) Resume();
            else if (_state == TimerState.Running) Pause();
        }

        // 停止计时并回到空闲
        public void Stop()
        {
            if (_state == TimerState.Idle) return;
            StopRoutine();
            SetState(TimerState.Idle);
            _onStoppedEvent?.Invoke();
            OnStopped?.Invoke();
            Log("Stop");
        }

        // 重置并重新开始
        public void Reset()
        {
            Play();
        }

        // 快进/设定:把当前进度设为剩余 remaining 秒(倒计时语义)
        public void SetTime(float remaining)
        {
            remaining = Mathf.Clamp(remaining, 0f, _duration);
            _elapsed = _duration - remaining;
            _lastWholeSecond = -1;
            // 跳过已越过的里程碑,避免快进瞬间集中触发
            for (int i = 0; i < _milestones.Count; i++)
                _milestones[i].Fired = RemainingTime <= _milestones[i].RemainingSeconds;
            Log($"SetTime remaining={remaining:F1}");
            EmitTime();
        }

        // 设定总时长
        public void SetDuration(float duration)
        {
            _duration = Mathf.Max(0f, duration);
        }

        // 设定计时模式
        public void SetMode(TimerMode mode)
        {
            _mode = mode;
        }

        private IEnumerator TickRoutine()
        {
            while (_elapsed < _duration)
            {
                if (_state == TimerState.Paused)
                {
                    yield return null;
                    continue;
                }
                _elapsed += Time.deltaTime;
                if (_elapsed > _duration) _elapsed = _duration;
                EmitTime();
                yield return null;
            }
            Finish();
        }

        // 每帧发出时间变化,并在跨整秒时发出滴答与里程碑检查
        private void EmitTime()
        {
            float display = DisplayTime;
            OnTimeChanged?.Invoke(display);

            int whole = Mathf.CeilToInt(display);
            if (whole != _lastWholeSecond)
            {
                _lastWholeSecond = whole;
                // 整秒事件总是触发,供显示刷新
                _onSecondTickEvent?.Invoke(whole);
                OnSecondTick?.Invoke(whole);
                // 滴答事件经门控后触发,供音频
                if (ShouldTick()) OnTick?.Invoke(whole);
            }

            CheckMilestones();
        }

        // 是否应在当前整秒触发滴答
        private bool ShouldTick()
        {
            if (!_enableTick) return false;
            if (_tickOnlyLastSeconds <= 0) return true;
            return RemainingTime <= _tickOnlyLastSeconds;
        }

        private void CheckMilestones()
        {
            float remaining = RemainingTime;
            for (int i = 0; i < _milestones.Count; i++)
            {
                var m = _milestones[i];
                if (m.Fired) continue;
                if (remaining <= m.RemainingSeconds)
                {
                    m.Fired = true;
                    m.Callback?.Invoke();
                    OnMilestone?.Invoke(m.RemainingSeconds);
                    Log($"Milestone {m.RemainingSeconds:F0}s");
                }
            }
        }

        private void ResetMilestones()
        {
            for (int i = 0; i < _milestones.Count; i++)
                _milestones[i].Fired = false;
        }

        private void Finish()
        {
            _elapsed = _duration;
            StopRoutine();
            EmitTime();
            SetState(TimerState.Finished);
            _onFinishedEvent?.Invoke();
            OnFinished?.Invoke();
            Log("Finished");
        }

        private void StopRoutine()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }
        }

        private void SetState(TimerState state)
        {
            if (_state == state) return;
            _state = state;
            _onStateChangedEvent?.Invoke(state);
            OnStateChanged?.Invoke(state);
        }

        private void Log(string msg)
        {
            if (_verboseLog) Debug.Log($"[TimerController] {msg} | state={_state} elapsed={_elapsed:F1} remaining={RemainingTime:F1}", this);
        }

#if ODIN_INSPECTOR
        [TitleGroup("调试")]
        [LabelText("状态"), ShowInInspector, ReadOnly]
        private TimerState DebugState => _state;

        [TitleGroup("调试")]
        [LabelText("已用时间"), ShowInInspector, ReadOnly]
        private float DebugElapsed => _elapsed;

        [TitleGroup("调试")]
        [LabelText("剩余时间"), ShowInInspector, ReadOnly]
        private float DebugRemaining => RemainingTime;

        [TitleGroup("调试")]
        [LabelText("进度"), ShowInInspector, ReadOnly, ProgressBar(0f, 1f)]
        private float DebugProgress => Progress;

        [TitleGroup("调试")]
        [ButtonGroup("调试/控制")]
        [Button("开始")]
        private void DebugPlay() => Play();

        [ButtonGroup("调试/控制")]
        [Button("暂停/恢复")]
        private void DebugToggle() => TogglePause();

        [ButtonGroup("调试/控制")]
        [Button("停止")]
        private void DebugStop() => Stop();

        [ButtonGroup("调试/控制")]
        [Button("重置")]
        private void DebugReset() => Reset();

        [TitleGroup("调试")]
        [Button("快进到设定时间")]
        private void DebugJump() => SetTime(_debugJumpTo);
#endif
    }
}
