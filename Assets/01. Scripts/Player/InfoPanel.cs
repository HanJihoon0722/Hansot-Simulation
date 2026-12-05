// 조준점 오른쪽에 뜨는 설명 패널. 맨 위 조작 안내 칩, 주문 전표 모양 종이(이름, 눈송이, 내용물, 메모, 게이지), 오른쪽 체온계를 그린다
using System.Collections.Generic;
using System.Text;
using Dosirak.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Dosirak.Player
{
    // 무엇을 보일지는 대상(IInfoSource)과 PlayerInteractor.Hints가 정하고, 이 패널은 그리기만 한다.
    public class InfoPanel : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private PlayerController controller;
        [SerializeField] private GameObject panel;
        [Header("조작 안내 칩")]
        [SerializeField] private GameObject hintRow;
        [Tooltip("칩 본. 자식 \"입력\"(가로 묶음)과 \"문구\"(TMP)를 가진다. 꺼 둔 채로 두고 복제해 쓴다.")]
        [SerializeField] private GameObject hintTemplate;
        [Tooltip("마우스 버튼 그림 본(Image). 누를 버튼에 맞춰 그림을 바꾼다.")]
        [SerializeField] private Image mouseGlyph;
        [Tooltip("키보드 키 본. 사각 키 그림(Image)에 글자(TMP 자식)를 넣는다.")]
        [SerializeField] private Image keyGlyph;
        [SerializeField] private Sprite mouseLeft;
        [SerializeField] private Sprite mouseRight;
        [Header("전표")]
        [SerializeField] private GameObject paper;
        [SerializeField] private TMP_Text title;
        [SerializeField] private GameObject coldMark;
        [Tooltip("내용물 줄 본. 자식 \"아이콘\"(RawImage), \"이름\", \"값\"(TMP)을 가진다.")]
        [SerializeField] private GameObject rowTemplate;
        [SerializeField] private GameObject divider;
        [SerializeField] private TMP_Text note;
        [Header("게이지")]
        [SerializeField] private GameObject gaugeGroup;
        [SerializeField] private TMP_Text gaugeName;
        [Tooltip("Filled Horizontal. 스프라이트가 있어야 차오른다.")]
        [SerializeField] private Image gaugeFill;
        [SerializeField] private RectTransform goodLine;
        [SerializeField] private RectTransform burntLine;
        [SerializeField] private TMP_Text gaugeText;
        [Header("체온계")]
        [SerializeField] private GameObject thermometer;
        [Tooltip("Filled Vertical, 아래에서 위로 찬다.")]
        [SerializeField] private Image thermoFill;
        [SerializeField] private TMP_Text thermoText;
        [SerializeField] private Color frozenColor = new Color(0.3f, 0.6f, 0.95f);
        [SerializeField] private Color normalColor = new Color(0.17f, 0.13f, 0.09f);

        private readonly InfoSheet sheet = new InfoSheet();
        private readonly List<GameObject> rows = new List<GameObject>();
        private readonly List<GameObject> chips = new List<GameObject>();
        private readonly List<IInfoSource> found = new List<IInfoSource>();
        private readonly StringBuilder hintKey = new StringBuilder();
        private string shownHints = "";

        private void Awake()
        {
            hintTemplate.SetActive(false);
            rowTemplate.SetActive(false);
            mouseGlyph.gameObject.SetActive(false);
            keyGlyph.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            var show = controller.IsActive && Fill();
            if (panel.activeSelf != show) panel.SetActive(show);
        }

        // 대상 설명이 있으면 안내와 함께, 안내만 있으면 안내만, 둘 다 없으면 손에 든 것의 설명을 보인다.
        private bool Fill()
        {
            sheet.Clear();
            FindSource(interactor.Target)?.Describe(sheet);
            var hints = interactor.Hints;
            if (sheet.IsEmpty && hints.Count == 0) Held()?.Describe(sheet);

            ShowHints(hints);
            var hasSheet = !sheet.IsEmpty;
            paper.SetActive(hasSheet);
            thermometer.SetActive(hasSheet && sheet.HasThermometer);
            if (hasSheet) ShowSheet();
            return hints.Count > 0 || hasSheet;
        }

        // 맞은 것에서 가장 가까운 설명 대상. 그 위에 걸린 물건까지 맡는 대상(튀김기 칸)이 있으면 그것.
        private IInfoSource FindSource(GameObject target)
        {
            if (target == null) return null;
            var source = target.GetComponentInParent<IInfoSource>();
            if (source == null) return null;
            for (var t = ((Component)source).transform.parent; t != null; t = t.parent)
            {
                t.GetComponents(found);
                foreach (var outer in found)
                    if (outer.CoversHeldItems) return outer;
            }
            return source;
        }

        private IInfoSource Held()
        {
            if (interactor.HeldWhole != null) return interactor.HeldWhole;
            var pieces = interactor.HeldPieces;
            return pieces.Count > 0 ? pieces[pieces.Count - 1] : null;
        }

        // 안내가 바뀐 프레임에만 칩을 다시 만든다.
        private void ShowHints(IReadOnlyList<ActionHint> hints)
        {
            hintKey.Clear();
            foreach (var h in hints) hintKey.Append(h.Action.name).Append(h.Alt?.name).Append(h.Hold).Append(h.Label).Append('|');
            var key = hintKey.ToString();
            hintRow.SetActive(hints.Count > 0);
            if (key == shownHints) return;
            shownHints = key;
            foreach (var chip in chips) Destroy(chip);
            chips.Clear();
            foreach (var h in hints)
            {
                var chip = Instantiate(hintTemplate, hintTemplate.transform.parent);
                chip.SetActive(true);
                var inputs = chip.transform.Find("입력");
                AddGlyph(inputs, h.Action);
                if (h.Alt != null) AddGlyph(inputs, h.Alt);
                chip.transform.Find("문구").GetComponent<TMP_Text>().text = h.Hold ? $"{h.Label} <size=75%>길게</size>" : h.Label;
                chips.Add(chip);
            }
        }

        // 마우스 버튼이면 그 버튼만 빨간 마우스 그림을, 아니면 키 이름을 넣은 사각 키를 붙인다.
        private void AddGlyph(Transform parent, InputAction action)
        {
            var mouse = MouseButton(action);
            if (mouse != null)
            {
                var image = Instantiate(mouseGlyph, parent);
                image.sprite = mouse;
                image.gameObject.SetActive(true);
                return;
            }
            var keyCap = Instantiate(keyGlyph, parent);
            keyCap.GetComponentInChildren<TMP_Text>().text = action.GetBindingDisplayString(InputBinding.DisplayStringOptions.DontIncludeInteractions);
            keyCap.gameObject.SetActive(true);
        }

        private Sprite MouseButton(InputAction action)
        {
            foreach (var binding in action.bindings)
            {
                if (binding.isComposite || binding.isPartOfComposite) continue;
                var path = binding.effectivePath;
                if (path == "<Mouse>/leftButton") return mouseLeft;
                if (path == "<Mouse>/rightButton") return mouseRight;
            }
            return null;
        }

        private void ShowSheet()
        {
            title.text = sheet.Title;
            coldMark.SetActive(sheet.Cold);

            var list = sheet.Rows;
            while (rows.Count < list.Count)
            {
                var row = Instantiate(rowTemplate, rowTemplate.transform.parent);
                row.transform.SetSiblingIndex(rowTemplate.transform.GetSiblingIndex() + rows.Count + 1);
                rows.Add(row);
            }
            for (var i = 0; i < rows.Count; i++)
            {
                var on = i < list.Count;
                if (rows[i].activeSelf != on) rows[i].SetActive(on);
                if (!on) continue;
                var t = rows[i].transform;
                var icon = t.Find("아이콘").GetComponent<RawImage>();
                icon.texture = list[i].Icon;
                icon.enabled = list[i].Icon != null;
                t.Find("이름").GetComponent<TMP_Text>().text = list[i].Name;
                t.Find("값").GetComponent<TMP_Text>().text = list[i].Value;
            }

            note.gameObject.SetActive(sheet.Note.Length > 0);
            note.text = sheet.Note;
            divider.SetActive(list.Count > 0 || sheet.Note.Length > 0 || sheet.HasGauge);

            gaugeGroup.SetActive(sheet.HasGauge);
            if (sheet.HasGauge)
            {
                gaugeName.text = sheet.GaugeName;
                gaugeFill.fillAmount = sheet.Gauge;
                SetLine(goodLine, sheet.GaugeMarks.x);
                SetLine(burntLine, sheet.GaugeMarks.y);
                gaugeText.text = sheet.GaugeText;
            }

            if (sheet.HasThermometer)
            {
                thermoFill.fillAmount = sheet.Temperature;
                thermoText.text = sheet.Frozen ? "얼음" : $"{Mathf.RoundToInt(sheet.Temperature * 100f)}%";
                thermoText.color = sheet.Frozen ? frozenColor : normalColor;
            }
        }

        private static void SetLine(RectTransform line, float at)
        {
            line.anchorMin = new Vector2(at, 0f);
            line.anchorMax = new Vector2(at, 1f);
            line.anchoredPosition = Vector2.zero;
        }
    }
}
