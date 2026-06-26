using System;

using UnityEngine;
using TMPro;

#if ODIN_INSPECTOR
using Sirenix.OdinInspector;
#endif

namespace VRTimer
{
    // 计时文本显示 - 订阅 TimerController,仅在整秒变化时刷新 TMP 文本,避免每帧 GC
    [AddComponentMenu("VRTimer/Timer Display")]
    public class TimerDisplay : MonoBehaviour
    {
#if ODIN_INSPECTOR
        [TitleGroup("引用")]
        [LabelText("计时器"), Required]
#endif
        [SerializeField] private TimerController _controller;

#if ODIN_INSPECTOR
        [TitleGroup("引用")]
        [LabelText("文本组件"), Required]
#endif
        [SerializeField] private TMP_Text _text;

#if ODIN_INSPECTOR
        [TitleGroup("引用")]
        [LabelText("字体")]
#endif
        [SerializeField] private TMP_FontAsset _fontAsset;

#if ODIN_INSPECTOR
        [TitleGroup("显示配置")]
        [LabelText("前缀文本")]
#endif
        [SerializeField] private string _prefix = "";

#if ODIN_INSPECTOR
        [TitleGroup("显示配置")]
        [LabelText("后缀文本")]
#endif
        [SerializeField] private string _suffix = "";

#if ODIN_INSPECTOR
        [TitleGroup("显示配置")]
        [LabelText("使用自定义格式")]
#endif
        [SerializeField] private bool _useCustomFormat = false;

#if ODIN_INSPECTOR
        [TitleGroup("显示配置")]
        [LabelText("自定义格式"), Tooltip("TimeSpan 格式字符串,如 mm\\:ss 或 hh\\:mm\\:ss")]
        [ShowIf("_useCustomFormat")]
#endif
        [SerializeField] private string _customFormat = "mm\\:ss";

#if ODIN_INSPECTOR
        [TitleGroup("朝向相机")]
        [LabelText("始终面朝相机")]
#endif
        [SerializeField] private bool _faceCamera = false;

#if ODIN_INSPECTOR
        [TitleGroup("朝向相机")]
        [LabelText("目标相机"), Tooltip("留空则自动使用 Camera.main")]
        [ShowIf("_faceCamera")]
#endif
        [SerializeField] private Camera _targetCamera;

        private void Awake()
        {
            if (_faceCamera && _targetCamera == null) _targetCamera = Camera.main;
        }

        private void Start()
        {
            if (_fontAsset != null && _text != null) _text.font = _fontAsset;
            // 初始化文本为当前显示时间
            if (_controller != null) Refresh(Mathf.CeilToInt(_controller.DisplayTime));
        }

        private void OnEnable()
        {
            if (_controller == null) return;
            _controller.OnSecondTick += Refresh;
        }

        private void OnDisable()
        {
            if (_controller == null) return;
            _controller.OnSecondTick -= Refresh;
        }

        private void LateUpdate()
        {
            if (!_faceCamera || _text == null) return;
            if (_targetCamera == null) _targetCamera = Camera.main;
            if (_targetCamera == null) return;
            Vector3 dir = _text.transform.position - _targetCamera.transform.position;
            if (dir.sqrMagnitude < 1e-6f) return;
            _text.transform.rotation = Quaternion.LookRotation(dir, _targetCamera.transform.up);
        }

        // 整秒变化时刷新文本
        private void Refresh(int wholeSeconds)
        {
            if (_text == null) return;
            _text.text = _prefix + FormatTime(wholeSeconds) + _suffix;
        }

        // 格式化整秒为时间字符串
        private string FormatTime(int totalSeconds)
        {
            if (totalSeconds < 0) totalSeconds = 0;
            var span = TimeSpan.FromSeconds(totalSeconds);
            if (_useCustomFormat) return span.ToString(_customFormat);
            // 自适应:大于等于1小时显示 HH:MM:SS,否则 MM:SS
            if (totalSeconds >= 3600)
                return $"{(int)span.TotalHours:00}:{span.Minutes:00}:{span.Seconds:00}";
            return $"{span.Minutes:00}:{span.Seconds:00}";
        }
    }
}
