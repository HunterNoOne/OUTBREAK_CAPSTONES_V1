using Fusion;

public partial class PlayerController
{
    [Networked] public NetworkBool HasCompletedClassroomQuiz { get; private set; }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    public void RPC_MarkQuizCompleted()
    {
        HasCompletedClassroomQuiz = true;
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    public void RPC_LeaveDesk()
    {
        if (CurrentDesk != null)
        {
            CurrentDesk.ReleaseSeat(Object.InputAuthority);
            CurrentDesk = null;
        }
        IsSeated = false;
    }
}
