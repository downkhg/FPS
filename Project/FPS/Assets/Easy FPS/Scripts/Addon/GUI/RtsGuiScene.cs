using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// RTS 전술 화면 GUI 프리팹 컴포넌트
/// 프리팹(RtsHudPanel.prefab)에 미리 배치되어 인스펙터에 등록된 9개 슬롯 참조를 바인딩해 사용합니다.
/// </summary>
public class RtsGuiScene : GuiSceneBase
{
    private const int COMMAND_SLOT_COUNT = 9;

    [Header("RTS HUD Controls")]
    [SerializeField]
    private TextMeshProUGUI m_txtModeHeader;

    [SerializeField]
    private TextMeshProUGUI m_txtTacticalStatus;

    [SerializeField]
    private Button m_btnReturnToFps;

    [Header("Commander 3x3 Command Card (인스펙터 등록 참조)")]
    [SerializeField]
    private RectTransform m_rtCommandCardPanel;

    [SerializeField]
    private Button[] m_arrSlotButtons = new Button[COMMAND_SLOT_COUNT];

    [SerializeField]
    private Image[] m_arrSlotBackgrounds = new Image[COMMAND_SLOT_COUNT];

    [SerializeField]
    private TextMeshProUGUI[] m_arrSlotLabels = new TextMeshProUGUI[COMMAND_SLOT_COUNT];

    private bool m_bCommandCardBound = false;
    private bool m_bEventsBound = false;
    private int m_nSelectedUnitCount = 0;
    private ERtsCommanderSlotAction m_ePendingAction = ERtsCommanderSlotAction.None;

    private readonly Color m_colorSlotNormal = new Color(0.14f, 0.20f, 0.28f, 0.94f);
    private readonly Color m_colorSlotDisabled = new Color(0.10f, 0.12f, 0.15f, 0.65f);
    private readonly Color m_colorSlotPending = new Color(0.82f, 0.52f, 0.12f, 0.98f);
    private readonly Color m_colorSlotUtility = new Color(0.16f, 0.34f, 0.26f, 0.94f);

    private void Reset()
    {
        ApplyRtsScenePolicy();
    }

    public override void Initialize(GUIManager _cManager)
    {
        ApplyRtsScenePolicy();
        base.Initialize(_cManager);

        if (m_cManager != null && m_btnReturnToFps != null)
        {
            m_btnReturnToFps.onClick.RemoveAllListeners();
            m_btnReturnToFps.onClick.AddListener(m_cManager.SwitchToFpsScene);
        }

        BindCommandCardSlots();
        RefreshCommandCardVisuals();
    }

    public override void OnEnter()
    {
        base.OnEnter();
        BindCommandCardSlots();
        BindCommanderEvents();

        if (PlayModeManager.s_cInstance != null)
        {
            if (PlayModeManager.s_cInstance.SelectionManager != null)
            {
                m_nSelectedUnitCount = PlayModeManager.s_cInstance.SelectionManager.SelectedUnits.Count;
            }
            if (PlayModeManager.s_cInstance.CommandController != null)
            {
                m_ePendingAction = PlayModeManager.s_cInstance.CommandController.PendingTargetCommand;
            }
        }

        RefreshCommandCardVisuals();
    }

    public override void OnExit()
    {
        UnbindCommanderEvents();
        base.OnExit();
    }

    private void OnDestroy()
    {
        UnbindCommanderEvents();
    }

    private void ApplyRtsScenePolicy()
    {
        m_bIsPlayableScene = true;
        m_bAllowsDirectFpsInput = false;
        m_bCanPause = true;
        m_bShowWorldHudBullets = false;
        m_eCursorLockMode = CursorLockMode.None;
        m_bCursorVisible = true;
    }

    public void SetTacticalStatus(string _strStatus)
    {
        if (m_txtTacticalStatus != null)
        {
            m_txtTacticalStatus.text = _strStatus;
        }
    }

    /// <summary>
    /// 인스펙터에 등록된 9개 슬롯 버튼/라벨에 이벤트와 표시 문구를 연결합니다. (런타임 오브젝트 생성 없음)
    /// </summary>
    private void BindCommandCardSlots()
    {
        if (m_bCommandCardBound) return;
        m_bCommandCardBound = true;

        RtsCommandSlotInfo[] arrSlots = UnitCommandController.s_arrCommanderSlots;
        for (int i = 0; i < COMMAND_SLOT_COUNT && i < arrSlots.Length; i++)
        {
            RtsCommandSlotInfo sSlot = arrSlots[i];
            ERtsCommanderSlotAction eAction = sSlot.m_eAction;

            if (m_arrSlotButtons != null && i < m_arrSlotButtons.Length && m_arrSlotButtons[i] != null)
            {
                m_arrSlotButtons[i].onClick.RemoveAllListeners();
                m_arrSlotButtons[i].onClick.AddListener(() => OnClickCommandSlot(eAction));
            }

            if (m_arrSlotLabels != null && i < m_arrSlotLabels.Length && m_arrSlotLabels[i] != null)
            {
                m_arrSlotLabels[i].text = $"<color=#FFD95A>[{sSlot.m_strHotkeyLabel}]</color>\n{sSlot.m_strTitle}";
            }
        }
    }

    private void OnClickCommandSlot(ERtsCommanderSlotAction _eAction)
    {
        if (PlayModeManager.s_cInstance != null && PlayModeManager.s_cInstance.CommandController != null)
        {
            PlayModeManager.s_cInstance.CommandController.TriggerCommanderAction(_eAction);
        }
    }

    private void BindCommanderEvents()
    {
        if (m_bEventsBound || PlayModeManager.s_cInstance == null) return;

        if (PlayModeManager.s_cInstance.SelectionManager != null)
        {
            PlayModeManager.s_cInstance.SelectionManager.OnSelectionCountChanged += HandleSelectionCountChanged;
        }

        if (PlayModeManager.s_cInstance.CommandController != null)
        {
            PlayModeManager.s_cInstance.CommandController.OnPendingTargetCommandChanged += HandlePendingCommandChanged;
        }

        m_bEventsBound = true;
    }

    private void UnbindCommanderEvents()
    {
        if (!m_bEventsBound || PlayModeManager.s_cInstance == null) return;

        if (PlayModeManager.s_cInstance.SelectionManager != null)
        {
            PlayModeManager.s_cInstance.SelectionManager.OnSelectionCountChanged -= HandleSelectionCountChanged;
        }

        if (PlayModeManager.s_cInstance.CommandController != null)
        {
            PlayModeManager.s_cInstance.CommandController.OnPendingTargetCommandChanged -= HandlePendingCommandChanged;
        }

        m_bEventsBound = false;
    }

    private void HandleSelectionCountChanged(int _nSelectedCount)
    {
        m_nSelectedUnitCount = _nSelectedCount;
        RefreshCommandCardVisuals();
    }

    private void HandlePendingCommandChanged(ERtsCommanderSlotAction _ePending)
    {
        m_ePendingAction = _ePending;
        RefreshCommandCardVisuals();
    }

    private void RefreshCommandCardVisuals()
    {
        if (m_arrSlotButtons == null || m_arrSlotBackgrounds == null) return;

        RtsCommandSlotInfo[] arrSlots = UnitCommandController.s_arrCommanderSlots;
        for (int i = 0; i < COMMAND_SLOT_COUNT && i < arrSlots.Length; i++)
        {
            if (i >= m_arrSlotButtons.Length || i >= m_arrSlotBackgrounds.Length) break;

            Button btnSlot = m_arrSlotButtons[i];
            Image imgBg = m_arrSlotBackgrounds[i];
            if (btnSlot == null || imgBg == null) continue;

            RtsCommandSlotInfo sSlot = arrSlots[i];
            bool bCanUse = !sSlot.m_bRequiresSelection || m_nSelectedUnitCount > 0;
            btnSlot.interactable = bCanUse;

            if (m_ePendingAction != ERtsCommanderSlotAction.None && sSlot.m_eAction == m_ePendingAction)
            {
                imgBg.color = m_colorSlotPending;
            }
            else if (!bCanUse)
            {
                imgBg.color = m_colorSlotDisabled;
            }
            else if (!sSlot.m_bRequiresSelection)
            {
                imgBg.color = m_colorSlotUtility;
            }
            else
            {
                imgBg.color = m_colorSlotNormal;
            }
        }
    }
}
