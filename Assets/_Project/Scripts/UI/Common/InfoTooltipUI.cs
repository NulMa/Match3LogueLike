using TMPro;
using UnityEngine;

namespace Match3.UI
{
    // 범용 홀드 툴팁 팝업. 제목 + 본문 텍스트만 표시.
    // EnemyHUDUI의 인텐트·특성 아이콘에서 공유 사용.
    public class InfoTooltipUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _bodyText;

        private CanvasGroup _cg;

        private void Awake()
        {
            _cg = GetComponent<CanvasGroup>();
            if (_cg == null) _cg = gameObject.AddComponent<CanvasGroup>();
            TextMeshProStyleUtility.ApplyDefaultFontToChildren(transform);
            Hide();
        }

        public void Show(string title, string body)
        {
            if (_titleText != null) _titleText.text = title;
            if (_bodyText  != null) _bodyText.text  = body;
            transform.SetAsLastSibling();
            CanvasGroupVisibility.SetVisible(_cg, true, false);
        }

        public void Hide()
        {
            CanvasGroupVisibility.SetVisible(_cg, false, false);
        }
    }
}
