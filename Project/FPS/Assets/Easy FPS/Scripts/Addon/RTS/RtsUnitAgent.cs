using UnityEngine;

/// <summary>
/// RTS 모드에서 유닛(PC 지휘관 및 NPC)이 수신하는 명령 종류
/// </summary>
public enum ERtsCommandType
{
    None,
    Move,
    AttackMove,
    AttackTarget,
    Hold,
    Follow
}

/// <summary>
/// PC 및 NPC에 부착되어 RTS 모드에서의 선택 링(Selection Ring) 표시와
/// 이동/집중 사격/홀드/PC 추종 명령 실행을 담당하는 컴포넌트
/// </summary>
[RequireComponent(typeof(Player))]
public class RtsUnitAgent : MonoBehaviour
{
    [Header("Unit Identity")]
    [Tooltip("아군 여부 (true면 플레이어가 RTS 모드에서 선택 및 명령 가능)")]
    [SerializeField]
    private bool m_bIsAlly = true;

    [Header("Command Execution Settings")]
    [SerializeField]
    private float m_fStopDistance = 0.8f;

    [SerializeField]
    private float m_fFollowDistance = 3.0f;

    [SerializeField]
    private float m_fAttackRange = 16f;

    [SerializeField]
    private float m_fFireInterval = 0.35f;

    [Header("Selection Ring & Marker (인스펙터 등록 참조)")]
    [SerializeField]
    private LineRenderer m_lrSelectionRing;

    [SerializeField]
    private MeshRenderer m_mrRoleMarker;

    [SerializeField]
    private Material m_matCommanderRing;

    [SerializeField]
    private Material m_matAllyRing;

    [SerializeField]
    private float m_fRingRadius = 0.85f;

    [SerializeField]
    private float m_fRingHeightOffset = 0.08f;

    private Player m_cPlayer;

    private bool m_bIsSelected = false;
    private ERtsCommandType m_eCurrentCommand = ERtsCommandType.None;
    private Vector3 m_vMoveDestination;
    private Transform m_trAttackTarget;
    private Transform m_trFollowLeader;
    private float m_fFireTimer = 0f;

    public Player UnitPlayer => m_cPlayer;
    public bool IsAlly
    {
        get => m_bIsAlly;
        set
        {
            m_bIsAlly = value;
            ApplyRingConfiguration();
        }
    }

    public bool IsSelected => m_bIsSelected;
    public ERtsCommandType CurrentCommand => m_eCurrentCommand;
    public bool HasActiveCommand => m_eCurrentCommand != ERtsCommandType.None;

    private void Awake()
    {
        m_cPlayer = GetComponent<Player>();
        CacheVisualReferences();
        ApplyRingConfiguration();
        SetSelected(false);

        AIController cAi = GetComponent<AIController>();
        if (cAi != null)
        {
            cAi.SetRtsUnitAgent(this);
        }
    }

    private void CacheVisualReferences()
    {
        if (m_lrSelectionRing == null)
        {
            Transform trRing = transform.Find("RTS_SelectionRing");
            if (trRing != null)
            {
                m_lrSelectionRing = trRing.GetComponent<LineRenderer>();
            }
        }

        if (m_mrRoleMarker == null)
        {
            Transform trMarker = transform.Find("RoleMarker");
            if (trMarker != null)
            {
                m_mrRoleMarker = trMarker.GetComponent<MeshRenderer>();
            }
        }
    }

    /// <summary>
    /// 프리팹에 미리 등록된 LineRenderer와 공유 머티리얼 에셋을 적용합니다. (런타임 할당 없음)
    /// </summary>
    private void ApplyRingConfiguration()
    {
        if (m_lrSelectionRing == null) return;

        bool bIsCommander = (m_cPlayer != null && m_cPlayer.IsPlayer);
        Material matShared = bIsCommander ? m_matCommanderRing : m_matAllyRing;
        if (matShared != null)
        {
            m_lrSelectionRing.sharedMaterial = matShared;
        }

        Color sRingColor = bIsCommander
            ? new Color(0.25f, 0.85f, 1f, 0.95f)
            : new Color(0.25f, 1f, 0.45f, 0.95f);

        m_lrSelectionRing.startColor = sRingColor;
        m_lrSelectionRing.endColor = sRingColor;

        const int nSegments = 32;
        if (m_lrSelectionRing.positionCount != nSegments)
        {
            m_lrSelectionRing.positionCount = nSegments;
        }

        for (int i = 0; i < nSegments; i++)
        {
            float fAngle = (float)i / nSegments * Mathf.PI * 2f;
            float fX = Mathf.Cos(fAngle) * m_fRingRadius;
            float fZ = Mathf.Sin(fAngle) * m_fRingRadius;
            m_lrSelectionRing.SetPosition(i, new Vector3(fX, m_fRingHeightOffset, fZ));
        }
    }

    /// <summary>
    /// 프리팹에 등록된 머리 위 역할 마커(RoleMarker)의 공유 머티리얼과 표시 여부를 제어합니다.
    /// </summary>
    public void SetRoleMarker(Material _matSharedMarker, bool _bVisible)
    {
        CacheVisualReferences();
        if (m_mrRoleMarker == null) return;

        if (_matSharedMarker != null)
        {
            m_mrRoleMarker.sharedMaterial = _matSharedMarker;
        }

        if (m_mrRoleMarker.gameObject.activeSelf != _bVisible)
        {
            m_mrRoleMarker.gameObject.SetActive(_bVisible);
        }
    }

    public void SetSelected(bool _bSelected)
    {
        m_bIsSelected = _bSelected && m_bIsAlly;
        if (m_lrSelectionRing != null)
        {
            m_lrSelectionRing.enabled = m_bIsSelected;
        }
    }

    // ==================== RTS 명령 수신 API ====================

    public void IssueMoveCommand(Vector3 _vDestination)
    {
        m_eCurrentCommand = ERtsCommandType.Move;
        m_vMoveDestination = _vDestination;
        m_trAttackTarget = null;
        m_trFollowLeader = null;
    }

    /// <summary>
    /// 어택땅(Attack-Move) 명령: 지정 위치로 이동하되 사거리 내 적과 조우하면 즉시 멈추고 교전하며,
    /// 주변에 적이 더 이상 없으면 지정 위치로 이동을 재개합니다.
    /// </summary>
    public void IssueAttackMoveCommand(Vector3 _vDestination)
    {
        m_eCurrentCommand = ERtsCommandType.AttackMove;
        m_vMoveDestination = _vDestination;
        m_trAttackTarget = null;
        m_trFollowLeader = null;
    }

    public void IssueAttackTargetCommand(Transform _trTarget)
    {
        if (_trTarget == null || _trTarget == transform) return;
        m_eCurrentCommand = ERtsCommandType.AttackTarget;
        m_trAttackTarget = _trTarget;
        m_trFollowLeader = null;
    }

    public void IssueHoldCommand()
    {
        m_eCurrentCommand = ERtsCommandType.Hold;
        m_trAttackTarget = null;
        m_trFollowLeader = null;
        if (m_cPlayer != null)
        {
            m_cPlayer.MoveWorld(Vector3.zero);
        }
    }

    public void IssueFollowCommand(Transform _trLeader)
    {
        if (_trLeader == null || _trLeader == transform) return;
        m_eCurrentCommand = ERtsCommandType.Follow;
        m_trFollowLeader = _trLeader;
        m_trAttackTarget = null;
    }

    public void ClearCommand()
    {
        m_eCurrentCommand = ERtsCommandType.None;
        m_trAttackTarget = null;
        m_trFollowLeader = null;
        if (m_cPlayer != null)
        {
            m_cPlayer.MoveWorld(Vector3.zero);
        }
    }

    // ==================== 명령 실행 루프 ====================

    private void Update()
    {
        if (m_cPlayer == null || m_cPlayer.IsDead)
        {
            if (m_bIsSelected) SetSelected(false);
            return;
        }

        if (!GUIManager.CanRunSimulation()) return;

        // PC는 FPS 직접 조작 중에는 PlayerController가 제어하므로 RTS 명령 실행 스킵
        if (m_cPlayer.IsPlayer && GUIManager.CanProcessGameplayInput())
        {
            return;
        }

        if (m_fFireTimer > 0f)
        {
            m_fFireTimer -= Time.deltaTime;
        }

        switch (m_eCurrentCommand)
        {
            case ERtsCommandType.Move:
                UpdateMoveCommand();
                break;

            case ERtsCommandType.AttackMove:
                UpdateAttackMoveCommand();
                break;

            case ERtsCommandType.AttackTarget:
                UpdateAttackTargetCommand();
                break;

            case ERtsCommandType.Hold:
                UpdateHoldCommand();
                break;

            case ERtsCommandType.Follow:
                UpdateFollowCommand();
                break;
        }
    }

    private void UpdateMoveCommand()
    {
        Vector3 vDiff = m_vMoveDestination - transform.position;
        vDiff.y = 0f;
        float fDist = vDiff.magnitude;

        if (fDist <= m_fStopDistance)
        {
            m_cPlayer.MoveWorld(Vector3.zero);
            m_eCurrentCommand = ERtsCommandType.None;
            return;
        }

        Vector3 vDir = vDiff / fDist;
        m_cPlayer.LookAtTarget(m_vMoveDestination + Vector3.up * 1.0f);
        m_cPlayer.MoveWorld(vDir);
    }

    /// <summary>
    /// 어택땅(Attack-Move): 사거리 내 조우한 적이 있으면 즉시 멈춰 교전하고,
    /// 사거리 내 적이 더 이상 없으면 지정된 목적지까지 이동을 계속합니다.
    /// </summary>
    private void UpdateAttackMoveCommand()
    {
        // 1. 현재 교전 대상이 살아있고 사거리 내인지 확인, 아니면 사거리 내 가장 가까운 적 탐색
        if (!IsValidHostileInRange(m_trAttackTarget, m_fAttackRange))
        {
            m_trAttackTarget = FindNearestHostile(m_fAttackRange);
        }

        // 2. 사거리 내 적이 있으면 즉시 멈추고 전투
        if (m_trAttackTarget != null)
        {
            m_cPlayer.MoveWorld(Vector3.zero);
            m_cPlayer.LookAtTarget(m_trAttackTarget.position + Vector3.up * 1.0f);
            if (m_fFireTimer <= 0f)
            {
                m_cPlayer.Shoot();
                m_fFireTimer = m_fFireInterval;
            }
            return;
        }

        // 3. 사거리 내 적이 더 이상 없으면 지정 위치로 이동
        Vector3 vDiff = m_vMoveDestination - transform.position;
        vDiff.y = 0f;
        float fDist = vDiff.magnitude;

        if (fDist <= m_fStopDistance)
        {
            m_cPlayer.MoveWorld(Vector3.zero);
            m_eCurrentCommand = ERtsCommandType.None;
            return;
        }

        Vector3 vDir = vDiff / fDist;
        m_cPlayer.LookAtTarget(m_vMoveDestination + Vector3.up * 1.0f);
        m_cPlayer.MoveWorld(vDir);
    }

    /// <summary>
    /// 제자리 사수(Hold): 이동하지 않고 사거리 내에 들어온 적을 즉시 공격합니다.
    /// </summary>
    private void UpdateHoldCommand()
    {
        m_cPlayer.MoveWorld(Vector3.zero);

        if (!IsValidHostileInRange(m_trAttackTarget, m_fAttackRange))
        {
            m_trAttackTarget = FindNearestHostile(m_fAttackRange);
        }

        if (m_trAttackTarget != null)
        {
            m_cPlayer.LookAtTarget(m_trAttackTarget.position + Vector3.up * 1.0f);
            if (m_fFireTimer <= 0f)
            {
                m_cPlayer.Shoot();
                m_fFireTimer = m_fFireInterval;
            }
        }
    }

    private bool IsValidHostileInRange(Transform _trTarget, float _fRange)
    {
        if (_trTarget == null || !_trTarget.gameObject.activeInHierarchy) return false;

        Player cTargetPlayer = _trTarget.GetComponent<Player>();
        if (cTargetPlayer != null && cTargetPlayer.IsDead) return false;

        if (!BulletScript.IsHostileTag(gameObject.tag, _trTarget.tag)) return false;

        Vector3 vDiff = _trTarget.position - transform.position;
        vDiff.y = 0f;
        return vDiff.sqrMagnitude <= _fRange * _fRange;
    }

    private Transform FindNearestHostile(float _fRange)
    {
        string strMyTag = gameObject.tag;
        Collider[] arrHits = Physics.OverlapSphere(transform.position, _fRange);

        Transform trClosest = null;
        float fClosestDistSq = float.MaxValue;

        for (int i = 0; i < arrHits.Length; i++)
        {
            Collider cHit = arrHits[i];
            if (cHit == null) continue;

            Player cCandidatePlayer = cHit.GetComponentInParent<Player>();
            Transform trCandidate = cCandidatePlayer != null ? cCandidatePlayer.transform : cHit.transform;
            if (trCandidate == transform) continue;
            if (cCandidatePlayer != null && cCandidatePlayer.IsDead) continue;

            if (!BulletScript.IsHostileTag(strMyTag, trCandidate.tag)) continue;

            Vector3 vDiff = trCandidate.position - transform.position;
            vDiff.y = 0f;
            float fDistSq = vDiff.sqrMagnitude;
            if (fDistSq < fClosestDistSq)
            {
                fClosestDistSq = fDistSq;
                trClosest = trCandidate;
            }
        }

        return trClosest;
    }

    private void UpdateAttackTargetCommand()
    {
        if (m_trAttackTarget == null || !m_trAttackTarget.gameObject.activeInHierarchy)
        {
            ClearCommand();
            return;
        }

        Player cTargetPlayer = m_trAttackTarget.GetComponent<Player>();
        if (cTargetPlayer != null && cTargetPlayer.IsDead)
        {
            ClearCommand();
            return;
        }

        Vector3 vDiff = m_trAttackTarget.position - transform.position;
        vDiff.y = 0f;
        float fDist = vDiff.magnitude;

        m_cPlayer.LookAtTarget(m_trAttackTarget.position + Vector3.up * 1.0f);

        if (fDist > m_fAttackRange)
        {
            m_cPlayer.MoveWorld(vDiff.normalized);
        }
        else
        {
            m_cPlayer.MoveWorld(Vector3.zero);
            if (m_fFireTimer <= 0f)
            {
                m_cPlayer.Shoot();
                m_fFireTimer = m_fFireInterval;
            }
        }
    }

    private void UpdateFollowCommand()
    {
        if (m_trFollowLeader == null || !m_trFollowLeader.gameObject.activeInHierarchy)
        {
            ClearCommand();
            return;
        }

        Vector3 vDiff = m_trFollowLeader.position - transform.position;
        vDiff.y = 0f;
        float fDist = vDiff.magnitude;

        if (fDist > m_fFollowDistance)
        {
            m_cPlayer.LookAtTarget(m_trFollowLeader.position + Vector3.up * 1.0f);
            m_cPlayer.MoveWorld(vDiff.normalized);
        }
        else
        {
            m_cPlayer.MoveWorld(Vector3.zero);
        }
    }
}
