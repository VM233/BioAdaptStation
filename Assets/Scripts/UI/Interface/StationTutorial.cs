using System;
using System.Collections.Generic;
using BioAdaptStation.Content;
using BioAdaptStation.Domain;
using BioAdaptStation.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    public sealed class StationTutorial : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] PassengerArtCatalog artwork;
        [SerializeField] StationScreenFlow screens;
        [SerializeField] Text description;
        [SerializeField] Text controls;
        [SerializeField] Text nextLabel;
        [SerializeField] Text pagination;
        [SerializeField] Button next;
        [SerializeField] Button previous;
        [SerializeField] Image[] bodies;
        [SerializeField] Image[] heads;
        TutorialTopic[] visibleTopics;
        int sequenceIndex;
        public int PageIndex { get; private set; }
        public int PageCount => visibleTopics == null ? 7 : visibleTopics.Length;
        public TutorialTopic CurrentTopic => (TutorialTopic)PageIndex;
        public void Bind(GameController controller, StationScreenFlow flow) { game = controller; screens = flow; }

        public void Configure(GameController controller, PassengerArtCatalog catalog, StationScreenFlow flow, Text body, Text keys,
            Text action, Text counter, Button forward, Button backward, Image[] bodyLayers, Image[] headLayers)
        {
            game = controller; artwork = catalog; screens = flow; description = body; controls = keys;
            nextLabel = action; pagination = counter; next = forward; previous = backward; bodies = bodyLayers; heads = headLayers;
        }

        void OnEnable()
        {
            if (!Application.isPlaying || game == null) return;
            next.onClick.AddListener(NextPage);
            previous.onClick.AddListener(PreviousPage);
            if (visibleTopics == null) ShowFirstPage(); else Present();
        }

        void OnDisable()
        {
            next.onClick.RemoveListener(NextPage);
            previous.onClick.RemoveListener(PreviousPage);
        }

        public void ShowFirstPage() { ShowTopics((TutorialTopic[])Enum.GetValues(typeof(TutorialTopic))); }
        public void ShowTopics(IReadOnlyList<TutorialTopic> topics)
        {
            if (topics == null || topics.Count == 0) throw new ArgumentException("A tutorial requires a topic.", nameof(topics));
            visibleTopics = new TutorialTopic[topics.Count];
            for (int i = 0; i < topics.Count; i++)
            {
                if (!Enum.IsDefined(typeof(TutorialTopic), topics[i])) throw new ArgumentOutOfRangeException(nameof(topics));
                visibleTopics[i] = topics[i];
            }
            sequenceIndex = 0; Present();
        }
        public void NextPage()
        {
            if (sequenceIndex == PageCount - 1) screens.CloseModal();
            else { sequenceIndex++; Present(); }
            StationScreenFlow.ClearSelection();
        }
        public void PreviousPage() { sequenceIndex = Mathf.Max(0, sequenceIndex - 1); Present(); StationScreenFlow.ClearSelection(); }

        void Present()
        {
            PageIndex = visibleTopics == null ? 0 : (int)visibleTopics[sequenceIndex];
            var rules = game.Rules;
            string[] pages =
            {
                "嘿！新来的！拿起适配器，准备开始干活！\n移动适配框，选择两位相邻的乘客。",
                "旋转适配框，再交换框内的两位乘客。\n也可以直接用鼠标拖动相邻棋子完成交换。",
                $"鱿鱼在被适配前，<color=#DD263B>每 {rules.SquidInterval} 次交换</color>会捣乱一次，\n与周围的一位可移动乘客随机换位！",
                $"别让孩子和家长分开！哭泣的孩子<color=#DD263B>无法移动</color>。\n分离<color=#DD263B>超过 {rules.ChildGraceSteps} 步就会失败</color>，快把家长带回去！",
                $"孢子需要被<color=#DD263B>横向、纵向各适配一次</color>才能转化。\n每 {rules.SporeInterval} 次交换，它会<color=#DD263B>感染周围九宫格</color>里的普通乘客。",
                "将适配因子和已适配乘客连成至少三个的直线，\n触发适配波，转化所有乘客，就能进入下一站！",
                $"第 7–9 站每 {rules.InfluxInterval} 步涌入一次，乘客从顶部进入、底部离开。\n预告显示未来五行，底部未适配的孢子会堵住所在列。\n先完成它的横纵适配，让队伍继续前进！"
            };
            string[] keyHints = { "W / ↑\nA / ←    S / ↓    D / →", "SPACE  旋转       ENTER  交换\n鼠标拖动  /  右键旋转", "", "", "", "?  随时查看教程", "" };
            PieceKind[][] kinds =
            {
                new[] { PieceKind.RoundPassenger, PieceKind.AngularPassenger, PieceKind.RoundPassenger },
                new[] { PieceKind.AngularPassenger, PieceKind.RoundPassenger, PieceKind.AngularPassenger },
                new[] { PieceKind.AngularPassenger, PieceKind.Squid, PieceKind.RoundPassenger },
                new[] { PieceKind.Parent, PieceKind.Child, PieceKind.Parent },
                new[] { PieceKind.RoundPassenger, PieceKind.Spore, PieceKind.Spore },
                new[] { PieceKind.Factor, PieceKind.RoundPassenger, PieceKind.Adapted },
                new[] { PieceKind.RoundPassenger, PieceKind.Spore, PieceKind.AngularPassenger }
            };
            description.supportRichText = true; description.text = pages[PageIndex]; controls.text = keyHints[PageIndex];
            controls.gameObject.SetActive(PageIndex < 2 || PageIndex == 5);
            controls.rectTransform.anchoredPosition = PageIndex == 5 ? new Vector2(864, -477) : new Vector2(864, -520);
            nextLabel.text = sequenceIndex == PageCount - 1 ? "开始工作  →" : "NEXT  →";
            pagination.text = (sequenceIndex + 1) + " / " + PageCount;
            previous.interactable = sequenceIndex > 0;
            for (int i = 0; i < bodies.Length; i++)
            {
                var role = artwork.Get(kinds[PageIndex][i]);
                bodies[i].transform.parent.gameObject.SetActive(PageIndex >= 2);
                bodies[i].sprite = role.ResolveBody(PageIndex == 3 && i > 0);
                heads[i].sprite = role.Head;
                heads[i].gameObject.SetActive(role.Head != null);
            }
        }
    }
}
