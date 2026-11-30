using Fusion;
using UnityEngine;

// PHASE 8 online sync: carries both players' positions (each in their own local coordinates).
// The other client renders the remote player mirrored (x and z flipped).
public class NetSync : NetworkBehaviour
{
    [Networked] public Vector3 P1Pos { get; set; }
    [Networked] public Vector3 P2Pos { get; set; }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void Rpc_SetPos(int playerIndex, Vector3 pos)
    {
        if (playerIndex == 1) P1Pos = pos;
        else P2Pos = pos;
    }

    public void SetPosLocal(int playerIndex, Vector3 pos)
    {
        if (HasStateAuthority)
        {
            if (playerIndex == 1) P1Pos = pos;
            else P2Pos = pos;
        }
        else
        {
            Rpc_SetPos(playerIndex, pos);
        }
    }
}
