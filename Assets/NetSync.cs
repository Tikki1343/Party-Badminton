using Fusion;
using UnityEngine;

// PHASE 8 online sync.
// - Positions: both players' positions (each in their own local coordinates).
//   The other client renders the remote player mirrored (x and z flipped).
// - Shots: when a player hits the shuttle, the shot flight data is published
//   (in the shooter's local coordinates). The receiver replays the flight mirrored.
// - Points: the receiver of a shot judges the point and publishes the score.
public class NetSync : NetworkBehaviour
{
    [Networked] public Vector3 P1Pos { get; set; }
    [Networked] public Vector3 P2Pos { get; set; }

    // Shot event (positions in the shooter's local coordinates)
    [Networked] public int ShotSeq { get; set; }
    [Networked] public int ShotFrom { get; set; }
    [Networked] public int ShotType { get; set; }
    [Networked] public Vector3 ShotTarget { get; set; }
    [Networked] public Vector3 ShotPhantom { get; set; }
    [Networked] public Vector3 ShotMirage { get; set; }
    [Networked] public float ShotDuration { get; set; }
    [Networked] public float ShotArc { get; set; }

    // Score (absolute: P1 = the player who is "1P" for this match)
    [Networked] public int ScoreP1 { get; set; }
    [Networked] public int ScoreP2 { get; set; }
    [Networked] public int PointSeq { get; set; }
    [Networked] public int LastScorer { get; set; }
    [Networked] public int ResetSeq { get; set; }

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

    void ApplyShot(int from, int type, Vector3 target, Vector3 phantom, Vector3 mirage, float duration, float arc)
    {
        ShotFrom = from;
        ShotType = type;
        ShotTarget = target;
        ShotPhantom = phantom;
        ShotMirage = mirage;
        ShotDuration = duration;
        ShotArc = arc;
        ShotSeq++;
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void Rpc_PublishShot(int from, int type, Vector3 target, Vector3 phantom, Vector3 mirage, float duration, float arc)
    {
        ApplyShot(from, type, target, phantom, mirage, duration, arc);
    }

    public void PublishShot(int from, int type, Vector3 target, Vector3 phantom, Vector3 mirage, float duration, float arc)
    {
        if (HasStateAuthority) ApplyShot(from, type, target, phantom, mirage, duration, arc);
        else Rpc_PublishShot(from, type, target, phantom, mirage, duration, arc);
    }

    void ApplyPoint(int s1, int s2, int scorer)
    {
        ScoreP1 = s1;
        ScoreP2 = s2;
        LastScorer = scorer;
        PointSeq++;
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void Rpc_PublishPoint(int s1, int s2, int scorer)
    {
        ApplyPoint(s1, s2, scorer);
    }

    public void PublishPoint(int s1, int s2, int scorer)
    {
        if (HasStateAuthority) ApplyPoint(s1, s2, scorer);
        else Rpc_PublishPoint(s1, s2, scorer);
    }

    void ApplyReset()
    {
        ScoreP1 = 0;
        ScoreP2 = 0;
        LastScorer = 1;
        ResetSeq++;
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void Rpc_PublishReset()
    {
        ApplyReset();
    }

    public void PublishReset()
    {
        if (HasStateAuthority) ApplyReset();
        else Rpc_PublishReset();
    }

    // Guard (defensive special) event: the receiver only needs it for the shield visual
    [Networked] public int GuardSeq { get; set; }
    [Networked] public int GuardFrom { get; set; }
    [Networked] public float GuardDur { get; set; }

    void ApplyGuard(int from, float dur)
    {
        GuardFrom = from;
        GuardDur = dur;
        GuardSeq++;
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void Rpc_PublishGuard(int from, float dur)
    {
        ApplyGuard(from, dur);
    }

    public void PublishGuard(int from, float dur)
    {
        if (HasStateAuthority) ApplyGuard(from, dur);
        else Rpc_PublishGuard(from, dur);
    }
}
