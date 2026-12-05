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
        [Tooltip("마우스 버튼 그림 본(Image). 누를 버튼에 맞춰 그림을 바꾼다. 마우스와 키 본은 길게 누를 때 켜는 자식 \"고리\"를 가진다.")]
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
        [Tooltip("게이지 막대의 세 구간. 덜 익음(연한 노랑), 잘 익음(주황 갈색), 탐(검붉은색). 색은 각 Image에서 정한다.")]
        [SerializeField] private RectTransform rawZone;
        [SerializeField] private RectTransform goodZone;
        [SerializeField] private RectTransform burntZone;
        [Tooltip("아직 차지 않은 부분을 어둡게 덮는 판. 진행률부터 끝까지 덮어, 덮인 곳도 구간 색이 흐리게 보인다.")]
        [SerializeField] private RectTransform gaugeCover;
        [SerializeField] private RectTransform goodLine;
        [SerializeField] private RectTransform burntLine;
        [SerializeField] private TMP_Text gaugeText;
        [Tooltip("진행률 글씨가 밝은 구간 위에 올라가는 진행률. 이보다 차면 글씨를 어둡게, 덜 차면 밝게 쓴다.")]
        [SerializeField] private float gaugeTextFlip = 0.12f;
        [SerializeField] private Color gaugeTextOnFill = new Color(0.17f, 0.13f, 0.09f);
        [SerializeField] private Color gaugeTextOnCover = new Color(0.96f, 0.93f, 0.87f);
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
                AddGlyph(inputs, h.Action, h.Hold);
                if (h.Alt != null) AddGlyph(inputs, h.Alt, h.Hold);
                chip.transform.Find("문구").GetComponent<TMP_Text>().text = h.Label;
                chips.Add(chip);
            }
        }

        // 마우스 버튼이면 그 버튼만 빨간 마우스 그림을, 아니면 키 이름을 넣은 사각 키를 붙인다. 길게 누르는 것은 고리를 두른다.
        private void AddGlyph(Transform parent, InputAction action, bool hold)
        {
            var mouse = MouseButton(action);
            Image glyph;
            if (mouse != null)
            {
                glyph = Instantiate(mouseGlyph, parent);
                glyph.sprite = mouse;
            }
            else
            {
                glyph = Instantiate(keyGlyph, parent);
                glyph.GetComponentInChildren<TMP_Text>().text = action.GetBindingDisplayString(InputBinding.DisplayStringOptions.DontIncludeInteractions);
            }
            glyph.transform.Find("고리").gameObject.SetActive(hold);
            glyph.gameObject.SetActive(true);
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
                SetSpan(rawZone, 0f, sheet.GaugeMarks.x);
                SetSpan(goodZone, sheet.GaugeMarks.x, sheet.GaugeMarks.y);
                SetSpan(burntZone, sheet.GaugeMarks.y, 1f);
                SetSpan(gaugeCover, sheet.Gauge, 1f);
                SetLine(goodLine, sheet.GaugeMarks.x);
                SetLine(burntLine, sheet.GaugeMarks.y);
                gaugeText.text = sheet.GaugeText;
                gaugeText.color = sheet.Gauge >= gaugeTextFlip ? gaugeTextOnFill : gaugeTextOnCover;
            }

            if (sheet.HasThermometer)
            {
                thermoFill.fillAmount = sheet.Temperature;
                thermoText.text = sheet.Frozen ? "얼음" : $"{Mathf.RoundToInt(sheet.Temperature * 100f)}%";
                thermoText.color = sheet.Frozen ? frozenColor : normalColor;
            }
        }

        // 막대의 from부터 to까지(0~1)를 채우도록 가로 앵커를 맞춘다.
        private static void SetSpan(RectTransform rect, float from, float to)
        {
            rect.anchorMin = new Vector2(from, 0f);
            rect.anchorMax = new Vector2(to, 1f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void SetLine(RectTransform line, float at)
        {
            line.anchorMin = new Vector2(at, 0f);
            line.anchorMax = new Vector2(at, 1f);
            line.anchoredPosition = Vector2.zero;
        }
    }
}
