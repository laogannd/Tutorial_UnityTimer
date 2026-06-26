using UnityEngine;

#if ODIN_INSPECTOR
using Sirenix.OdinInspector;
#endif

namespace VRTimer
{
    // 计时音频反馈 - 订阅 TimerController,在各时机用 PlayOneShot 播放对应音效
    [AddComponentMenu("VRTimer/Timer Audio")]
    [RequireComponent(typeof(AudioSource))]
    public class TimerAudio : MonoBehaviour
    {
#if ODIN_INSPECTOR
        [TitleGroup("引用")]
        [LabelText("计时器"), Required]
#endif
        [SerializeField] private TimerController _controller;

#if ODIN_INSPECTOR
        [TitleGroup("引用")]
        [LabelText("音频源"), Required]
#endif
        [SerializeField] private AudioSource _audioSource;

#if ODIN_INSPECTOR
        [TitleGroup("音效"), LabelText("开始")]
#endif
        [SerializeField] private AudioClip _startClip;

#if ODIN_INSPECTOR
        [TitleGroup("音效"), LabelText("暂停")]
#endif
        [SerializeField] private AudioClip _pauseClip;

#if ODIN_INSPECTOR
        [TitleGroup("音效"), LabelText("恢复")]
#endif
        [SerializeField] private AudioClip _resumeClip;

#if ODIN_INSPECTOR
        [TitleGroup("音效"), LabelText("结束")]
#endif
        [SerializeField] private AudioClip _finishClip;

#if ODIN_INSPECTOR
        [TitleGroup("音效"), LabelText("滴答")]
#endif
        [SerializeField] private AudioClip _tickClip;

#if ODIN_INSPECTOR
        [TitleGroup("音效"), LabelText("里程碑")]
#endif
        [SerializeField] private AudioClip _milestoneClip;

#if ODIN_INSPECTOR
        [TitleGroup("音量"), LabelText("音量"), Range(0f, 1f)]
#endif
        [SerializeField] private float _volume = 1f;

        private void Awake()
        {
            if (_audioSource == null) _audioSource = GetComponent<AudioSource>();
        }

        private void OnEnable()
        {
            if (_controller == null) return;
            _controller.OnStarted += PlayStart;
            _controller.OnPaused += PlayPause;
            _controller.OnResumed += PlayResume;
            _controller.OnFinished += PlayFinish;
            _controller.OnTick += PlayTick;
            _controller.OnMilestone += PlayMilestone;
        }

        private void OnDisable()
        {
            if (_controller == null) return;
            _controller.OnStarted -= PlayStart;
            _controller.OnPaused -= PlayPause;
            _controller.OnResumed -= PlayResume;
            _controller.OnFinished -= PlayFinish;
            _controller.OnTick -= PlayTick;
            _controller.OnMilestone -= PlayMilestone;
        }

        private void PlayStart() => PlayClip(_startClip);
        private void PlayPause() => PlayClip(_pauseClip);
        private void PlayResume() => PlayClip(_resumeClip);
        private void PlayFinish() => PlayClip(_finishClip);
        private void PlayTick(int wholeSeconds) => PlayClip(_tickClip);
        private void PlayMilestone(float remaining) => PlayClip(_milestoneClip);

        private void PlayClip(AudioClip clip)
        {
            if (clip == null || _audioSource == null) return;
            _audioSource.PlayOneShot(clip, _volume);
        }
    }
}
