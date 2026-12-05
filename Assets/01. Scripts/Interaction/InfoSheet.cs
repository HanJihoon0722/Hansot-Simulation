// 설명 패널 한 장에 보일 내용(이름, 눈송이, 내용물 줄, 메모, 게이지, 체온계)을 담는 그릇
using System.Collections.Generic;
using UnityEngine;

namespace Dosirak.Interaction
{
    public sealed class InfoSheet
    {
        public readonly struct Row
        {
            public readonly Texture2D Icon;
            public readonly string Name;
            // 오른쪽 끝에 붙는 값 ("x6"). 없으면 빈 글자.
            public readonly string Value;

            public Row(Texture2D icon, string name, string value)
            {
                Icon = icon;
                Name = name;
                Value = value;
            }
        }

        private readonly List<Row> rows = new List<Row>();

        public string Title { get; set; } = "";
        // 냉장 보관이 필요한 것이 있으면 이름 옆에 눈송이를 띄운다.
        public bool Cold { get; set; }
        public IReadOnlyList<Row> Rows => rows;
        // 내용물 아래 한 줄 (익힘 상태 등). 없으면 빈 글자.
        public string Note { get; set; } = "";

        public bool HasGauge { get; private set; }
        public string GaugeName { get; private set; } = "";
        public float Gauge { get; private set; }
        // 게이지에 긋는 선 두 개의 자리(0~1). 잘 익기 시작하는 곳과 타기 시작하는 곳.
        public Vector2 GaugeMarks { get; private set; }
        public string GaugeText { get; private set; } = "";

        public bool HasThermometer { get; private set; }
        public float Temperature { get; private set; }
        public bool Frozen { get; private set; }

        public bool IsEmpty => Title.Length == 0 && rows.Count == 0 && Note.Length == 0 && !HasGauge && !HasThermometer;

        public void AddRow(Texture2D icon, string name, string value = "") => rows.Add(new Row(icon, name, value));

        public void SetGauge(string name, float value, Vector2 marks, string text)
        {
            HasGauge = true;
            GaugeName = name;
            Gauge = Mathf.Clamp01(value);
            GaugeMarks = marks;
            GaugeText = text;
        }

        public void SetThermometer(float temperature, bool frozen)
        {
            HasThermometer = true;
            Temperature = Mathf.Clamp01(temperature);
            Frozen = frozen;
        }

        public void Clear()
        {
            rows.Clear();
            Title = "";
            Cold = false;
            Note = "";
            HasGauge = false;
            HasThermometer = false;
        }
    }
}
