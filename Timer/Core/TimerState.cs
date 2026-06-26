namespace VRTimer
{
    // 计时器状态
    public enum TimerState
    {
        // 空闲:未开始或已停止
        Idle,

        // 运行中
        Running,

        // 已暂停
        Paused,

        // 已结束:倒计时归零或正计时到达目标
        Finished
    }
}
