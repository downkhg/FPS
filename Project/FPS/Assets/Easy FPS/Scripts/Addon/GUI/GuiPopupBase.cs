using UnityEngine;

/// <summary>
/// 각 GUI 팝업 객체의 추상 기반 클래스
/// 프리팹에 미리 등록된 CanvasGroup을 인스펙터에서 참조하여 제어합니다.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public abstract class GuiPopupBase : MonoBehaviour, IGuiPopup
{
    [Header("Popup Layer & Mode Settings")]
    [Tooltip("기획 의도에 따른 팝업 소속 레이어")]
    [SerializeField]
    protected EPopupLayer m_ePopupLayer = EPopupLayer.Modal;

    [Tooltip("체크 시 비활성화 팝업(화면/시간 정지, 뒤쪽 입력 차단), 해제 시 활성화 팝업(게임 플레이 가능)")]
    [SerializeField]
    protected bool m_bBlocksGameplay = true;

    [Tooltip("팝업 프리팹 루트에 부착된 CanvasGroup 참조")]
    [SerializeField]
    protected CanvasGroup m_cgPopup;

    // 상위 GUI 관리자 및 팝업 관리자 컨텍스트 참조
    protected GUIManager m_cGuiManager;
    protected GuiPopupManager m_cPopupManager;

    protected bool m_bIsVisuallyHidden = false;

    public string PopupName => gameObject.name;

    public EPopupLayer Layer => m_ePopupLayer;

    public bool IsActive => gameObject.activeSelf;

    public bool IsVisuallyHidden => m_bIsVisuallyHidden;

    public bool BlocksGameplay => m_bBlocksGameplay;

    public virtual void Initialize(GUIManager _cGuiManager, GuiPopupManager _cPopupManager)
    {
        m_cGuiManager = _cGuiManager;
        m_cPopupManager = _cPopupManager;
        CacheCanvasGroup();
        ApplyRaycastSettings();
    }

    public virtual void OnOpen()
    {
        SetActive(true);
        SetVisualVisible(true);
        transform.SetAsLastSibling();
    }

    public virtual void OnClose()
    {
        m_bIsVisuallyHidden = false;
        SetActive(false);
    }

    public virtual void SetActive(bool _bActive)
    {
        if (gameObject.activeSelf != _bActive)
        {
            gameObject.SetActive(_bActive);
        }
    }

    public virtual void SetVisualVisible(bool _bVisible)
    {
        m_bIsVisuallyHidden = !_bVisible;
        CanvasGroup cgPopup = CacheCanvasGroup();
        if (cgPopup == null) return;

        if (_bVisible)
        {
            cgPopup.alpha = 1f;
            ApplyRaycastSettings();
        }
        else
        {
            cgPopup.alpha = 0f;
            cgPopup.interactable = false;
            cgPopup.blocksRaycasts = false;
        }
    }

    public virtual void OnResetForPool()
    {
        m_bIsVisuallyHidden = false;
        if (m_cgPopup != null)
        {
            m_cgPopup.alpha = 1f;
        }
    }

    protected CanvasGroup CacheCanvasGroup()
    {
        if (m_cgPopup == null)
        {
            m_cgPopup = GetComponent<CanvasGroup>();
        }
        return m_cgPopup;
    }

    protected void ApplyRaycastSettings()
    {
        CanvasGroup cgPopup = CacheCanvasGroup();
        if (cgPopup != null)
        {
            cgPopup.blocksRaycasts = m_bBlocksGameplay && !m_bIsVisuallyHidden;
            cgPopup.interactable = m_bBlocksGameplay && !m_bIsVisuallyHidden;
        }
    }

    protected void CloseSelf()
    {
        if (m_cPopupManager != null)
        {
            m_cPopupManager.ClosePopup(this);
        }
        else
        {
            OnClose();
        }
    }
}
