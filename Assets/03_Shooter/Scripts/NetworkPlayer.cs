using Fusion;

public class NetworkPlayer : NetworkBehaviour
{
    [Networked]
    public NetworkBool IsReady { get; set; }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    public void RPC_SetReady(NetworkBool ready)
    {
        IsReady = ready;
    }
}