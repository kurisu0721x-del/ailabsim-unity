using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AILabSim
{
    /// <summary>
    /// 入口脚本：空场景里建一个空 GameObject 挂上本脚本即可运行。
    /// 全部 UI（Canvas/顶栏/页签/滚动区/弹窗）运行时代码生成。
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        Simulation sim;
        GameState S => sim.S;

        Text topLine1, topLine2, toastText;
        RectTransform contentRoot;
        GameObject modalRoot;
        string currentTab = "overview";
        float dayTimer;
        float refreshTimer;
        float toastTimer;
        int lastSavedMonth = -1;

        static readonly string[] TabIds = { "overview", "rd", "board", "money", "infra", "capital" };
        static readonly string[] TabNames = { "总览", "研发", "榜单", "变现", "基建", "资本" };

        void Awake()
        {
            Application.targetFrameRate = 120;
            var loaded = SaveSystem.Load();
            sim = new Simulation(loaded ?? GameState.NewGame());
            sim.OnToast += ShowToast;
            sim.OnEventChoice += ShowEventModal;
            BuildUI();
            RefreshAll();
            if (loaded != null) ShowToast("已读取存档，欢迎回来。");
        }

        void Update()
        {
            if (S.Speed > 0 && !S.GameOver && modalRoot == null)
            {
                float interval = S.Speed == 1 ? 0.8f : S.Speed == 3 ? 0.27f : 0.08f;
                dayTimer += Time.deltaTime;
                while (dayTimer >= interval)
                {
                    dayTimer -= interval;
                    sim.AdvanceOneDay();
                    if (S.Month != lastSavedMonth)
                    {
                        lastSavedMonth = S.Month;
                        SaveSystem.Save(S); // 每月自动存档
                    }
                }
            }
            refreshTimer += Time.deltaTime;
            if (refreshTimer > 0.3f) { refreshTimer = 0f; RefreshTop(); RefreshContent(); }
            if (toastTimer > 0f)
            {
                toastTimer -= Time.deltaTime;
                if (toastTimer <= 0f && toastText != null) toastText.text = "";
            }
        }

        void OnApplicationPause(bool paused) { if (paused) SaveSystem.Save(S); }
        void OnApplicationQuit() { SaveSystem.Save(S); }

        // ================= UI 搭建 =================
        void BuildUI()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                es.transform.SetParent(transform, false);
            }
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            var bg = UIBuilder.Panel(canvasGo.transform, "Background", UIBuilder.Bg);
            UIBuilder.Stretch(bg.GetComponent<RectTransform>());

            // 顶栏
            var top = UIBuilder.Panel(canvasGo.transform, "TopBar", UIBuilder.Card);
            UIBuilder.SetRect(top.GetComponent<RectTransform>(),
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -190), Vector2.zero);
            topLine1 = UIBuilder.Label(top.transform, "", 40, UIBuilder.TextMain, TextAnchor.MiddleLeft, true);
            UIBuilder.SetRect(topLine1.rectTransform, new Vector2(0, 0.52f), Vector2.one, new Vector2(30, 0), new Vector2(-30, -6));
            topLine2 = UIBuilder.Label(top.transform, "", 30, UIBuilder.TextSub);
            UIBuilder.SetRect(topLine2.rectTransform, new Vector2(0, 0.06f), new Vector2(1, 0.52f), new Vector2(30, 0), new Vector2(-30, 0));

            // 速度控制
            var speedRow = UIBuilder.Row(canvasGo.transform, 76f);
            UIBuilder.SetRect(speedRow, new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -282), new Vector2(-20, -202));
            UIBuilder.Btn(speedRow, "⏸ 暂停", () => SetSpeed(0));
            UIBuilder.Btn(speedRow, "▶ 1x", () => SetSpeed(1));
            UIBuilder.Btn(speedRow, "⏩ 3x", () => SetSpeed(3));
            UIBuilder.Btn(speedRow, "⏭ 10x", () => SetSpeed(10));
            UIBuilder.Btn(speedRow, "💾 存档", () => { SaveSystem.Save(S); ShowToast("已存档。"); });

            // Toast
            toastText = UIBuilder.Label(canvasGo.transform, "", 30, UIBuilder.Warn, TextAnchor.MiddleCenter, true);
            UIBuilder.SetRect(toastText.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -352), new Vector2(-30, -292));

            // 滚动内容区
            var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image));
            scrollGo.transform.SetParent(canvasGo.transform, false);
            scrollGo.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            UIBuilder.SetRect(scrollGo.GetComponent<RectTransform>(),
                Vector2.zero, Vector2.one, new Vector2(16, 150), new Vector2(-16, -360));
            var viewport = UIBuilder.Panel(scrollGo.transform, "Viewport", new Color(0, 0, 0, 0));
            viewport.AddComponent<RectMask2D>();
            UIBuilder.Stretch(viewport.GetComponent<RectTransform>());
            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            var cv = content.GetComponent<VerticalLayoutGroup>();
            cv.spacing = 18; cv.padding = new RectOffset(6, 6, 6, 30);
            cv.childForceExpandWidth = true; cv.childForceExpandHeight = false;
            cv.childControlWidth = true; cv.childControlHeight = true;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var crt = content.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0, 1); crt.anchorMax = new Vector2(1, 1);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            contentRoot = crt;
            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = crt;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 60f;

            // 底栏页签
            var dock = UIBuilder.Panel(canvasGo.transform, "Dock", UIBuilder.Card);
            UIBuilder.SetRect(dock.GetComponent<RectTransform>(),
                Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 138));
            var dockRow = UIBuilder.Row(dock.transform, 118f, 10f);
            UIBuilder.SetRect(dockRow, Vector2.zero, Vector2.one, new Vector2(14, 10), new Vector2(-14, -10));
            for (int i = 0; i < TabIds.Length; i++)
            {
                string id = TabIds[i];
                UIBuilder.Btn(dockRow, TabNames[i], () => { currentTab = id; RefreshContent(); },
                    UIBuilder.CardLight, 34, 118f);
            }
        }

        void SetSpeed(int speed) { S.Speed = speed; RefreshTop(); }

        void ShowToast(string text)
        {
            if (toastText != null) toastText.text = text;
            toastTimer = 4f;
        }

        // ================= 刷新 =================
        void RefreshAll() { RefreshTop(); RefreshContent(); }

        void RefreshTop()
        {
            if (topLine1 == null) return;
            string speedText = S.Speed == 0 ? "已暂停" : S.Speed + "x";
            topLine1.text = $"{S.CompanyName}   {sim.DateText}   [{speedText}]";
            string rank = sim.PlayerBestRank >= 999 ? "未上榜" : "全球第 " + sim.PlayerBestRank;
            topLine2.text = $"现金 {Fmt.Money(S.Cash)}   估值 {Fmt.Money(S.Valuation)}   持股 {S.Equity:0.0}%   " +
                            $"声誉 {S.Reputation:0}   算力 {sim.TotalTf:0} TF   {rank}";
            topLine2.color = S.Cash < 0 ? UIBuilder.Bad : UIBuilder.TextSub;
        }

        void RefreshContent()
        {
            if (contentRoot == null) return;
            for (int i = contentRoot.childCount - 1; i >= 0; i--)
                Destroy(contentRoot.GetChild(i).gameObject);
            if (S.GameOver) { RenderGameOver(); return; }
            switch (currentTab)
            {
                case "overview": RenderOverview(); break;
                case "rd": RenderRd(); break;
                case "board": RenderBoard(); break;
                case "money": RenderMoney(); break;
                case "infra": RenderInfra(); break;
                case "capital": RenderCapital(); break;
            }
        }

        Text Line(Transform parent, string text, int size = 30, Color? color = null, float height = 44f)
        {
            var t = UIBuilder.Label(parent, text, size, color ?? UIBuilder.TextMain);
            t.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return t;
        }

        // ================= 各页签 =================
        void RenderOverview()
        {
            var card = UIBuilder.CardBox(contentRoot, "公司概览");
            Line(card, $"现金 {Fmt.Money(S.Cash)}    估值 {Fmt.Money(S.Valuation)}    持股 {S.Equity:0.0}%");
            Line(card, $"声誉 {S.Reputation:0}    士气 {S.Morale:0}    热度 {S.Hype * 100:0}%    已运营 {S.DayCount} 天");
            var r = S.LastMonthly;
            Line(card, $"上月营收 {Fmt.Money(r.SubRevenue + r.ApiRevenue)}（会员 {Fmt.Money(r.SubRevenue)} + API {Fmt.Money(r.ApiRevenue)}）", 30, UIBuilder.Good);
            Line(card, $"上月支出 {Fmt.Money(r.SalaryCost + r.MaintCost + r.CloudCost)}（薪资 {Fmt.Money(r.SalaryCost)} / 维护 {Fmt.Money(r.MaintCost)} / 云 {Fmt.Money(r.CloudCost)}）", 30, UIBuilder.Bad);
            Line(card, $"上月净利 {Fmt.Money(r.Net)}    总用户 {Fmt.Num(r.TotalSubs)}（付费 {Fmt.Num(r.PaidSubs)}）",
                30, r.Net >= 0 ? UIBuilder.Good : UIBuilder.Bad);

            if (S.ActiveQuest != null)
            {
                var q = UIBuilder.CardBox(contentRoot, "🎯 董事会任务");
                Line(q, S.ActiveQuest.Title, 32, UIBuilder.TextMain, 52f);
                Line(q, $"奖励 {Fmt.Money(S.ActiveQuest.RewardCash)} + 声誉 {S.ActiveQuest.RewardRep:0}    已完成 {S.BoardQuestsDone} 个", 28, UIBuilder.TextSub);
            }

            var news = UIBuilder.CardBox(contentRoot, "📰 行业动态");
            Line(news, S.LatestRivalNews, 30, UIBuilder.TextSub, 76f);

            var log = UIBuilder.CardBox(contentRoot, "📜 事件日志");
            int shown = 0;
            foreach (var e in S.EventLog)
            {
                if (shown++ >= 14) break;
                Line(log, $"[{e.Date}] {e.Text}", 27, UIBuilder.TextSub, 64f);
            }
        }

        void RenderRd()
        {
            var card = UIBuilder.CardBox(contentRoot, "🧪 模型研发");
            if (S.Training != null)
            {
                Line(card, $"训练中：{S.Training.Name}（{Catalog.Arch(S.Training.Arch).Label}）", 32, UIBuilder.Accent, 52f);
                var bar = UIBuilder.ProgressBar(card);
                bar.fillAmount = Mathf.Clamp01(S.Training.Progress);
                Line(card, $"进度 {S.Training.Progress * 100:0.0}%（算力 {sim.TotalTf:0} TF，算力越多训练越快）", 28, UIBuilder.TextSub);
                UIBuilder.Btn(card, "取消训练（回收部分投入）", () => { sim.CancelTraining(); RefreshAll(); }, null, 28, 72f);
            }
            else
            {
                Line(card, "选择架构立项新模型：", 30, UIBuilder.TextSub);
                foreach (var arch in Catalog.Arches)
                {
                    string id = arch.Id;
                    UIBuilder.Btn(card,
                        $"{arch.Label}  {Fmt.Money(arch.Cost)}  约{arch.BaseDays}天  基础Elo {arch.BaseElo:0}",
                        () => { if (sim.StartTraining(id)) RefreshAll(); }, null, 29, 80f);
                }
            }

            var models = UIBuilder.CardBox(contentRoot, "🤖 已发布模型（" + S.Models.Count + "）");
            if (S.Models.Count == 0) Line(models, "尚无模型，先立项训练一个吧。", 30, UIBuilder.TextSub);
            var sorted = new List<AiModel>(S.Models);
            sorted.Sort((a, b) => b.Overall.CompareTo(a.Overall));
            foreach (var m in sorted)
            {
                Line(models,
                    $"{m.Name}  综评 {m.Overall:0}  前端 {m.Frontend:0}  后端 {m.Backend:0}  多模态 {m.Multimodal:0}  ({m.ReleaseYear}/{m.ReleaseMonth})",
                    28, m == sim.BestModel ? UIBuilder.Accent : UIBuilder.TextMain, 58f);
            }
        }

        void RenderBoard()
        {
            var card = UIBuilder.CardBox(contentRoot, "🏆 全球模型综评榜");
            var rows = new List<KeyValuePair<string, float>>();
            foreach (var c in S.Competitors) rows.Add(new KeyValuePair<string, float>(c.Name + " · " + c.Org, c.Overall));
            foreach (var m in S.Models) if (!m.Sunset) rows.Add(new KeyValuePair<string, float>("★ " + m.Name + " · " + S.CompanyName, m.Overall));
            rows.Sort((a, b) => b.Value.CompareTo(a.Value));
            for (int i = 0; i < rows.Count && i < 30; i++)
            {
                bool mine = rows[i].Key.StartsWith("★");
                Line(card, $"{i + 1,2}. {rows[i].Key}    {rows[i].Value:0}", 29,
                    mine ? UIBuilder.Accent : UIBuilder.TextMain, 46f);
            }
        }

        void RenderMoney()
        {
            var card = UIBuilder.CardBox(contentRoot, "💰 会员变现");
            for (int i = 0; i < S.Tiers.Count; i++)
            {
                int idx = i;
                var t = S.Tiers[i];
                Line(card, $"{t.Name}：${t.Price:0}/月，用户 {Fmt.Num(t.Subs)}，月收 {Fmt.Money(t.Revenue)}", 30, UIBuilder.TextMain, 52f);
                if (t.Price > 0 || idx > 0)
                {
                    var row = UIBuilder.Row(card, 68f);
                    UIBuilder.Btn(row, "降价 $5", () => { sim.SetTierPrice(idx, S.Tiers[idx].Price - 5); RefreshAll(); }, null, 27, 68f);
                    UIBuilder.Btn(row, "涨价 $5", () => { sim.SetTierPrice(idx, S.Tiers[idx].Price + 5); RefreshAll(); }, null, 27, 68f);
                }
            }
            var r = S.LastMonthly;
            Line(card, $"API 月收入 {Fmt.Money(r.ApiRevenue)}（随模型实力与声誉增长）", 29, UIBuilder.TextSub, 58f);
            Line(card, "定价提示：涨价提升单用户收入但降低转化，降价反之。", 27, UIBuilder.TextSub, 58f);
        }

        void RenderInfra()
        {
            var gpu = UIBuilder.CardBox(contentRoot, $"🖥 算力基建（自有 {sim.OwnedTf:0} TF + 云 {S.CloudTf:0} TF）");
            for (int i = 0; i < Catalog.Gpus.Length; i++)
            {
                int idx = i;
                var g = Catalog.Gpus[i];
                int count = idx < S.GpuCounts.Count ? S.GpuCounts[idx] : 0;
                Line(gpu, $"{g.Name} ×{count}  {g.Tf:0}TF  {Fmt.Money(g.Price)}  维护 {Fmt.Money(g.Maint)}/月", 28, UIBuilder.TextMain, 50f);
                var row = UIBuilder.Row(gpu, 64f);
                UIBuilder.Btn(row, "购买", () => { if (sim.BuyGpu(idx)) RefreshAll(); }, null, 27, 64f);
                UIBuilder.Btn(row, "出售（55%）", () => { if (sim.SellGpu(idx)) RefreshAll(); }, null, 27, 64f);
            }
            var cloud = UIBuilder.CardBox(contentRoot, "☁️ 云算力租用（$420/TF/月）");
            Line(cloud, $"当前租用 {S.CloudTf:0} TF，月费 {Fmt.Money(S.CloudTf * 420)}。推理负载超出自有算力时按 $950/TF 溢价结算，提前租更划算。", 28, UIBuilder.TextSub, 84f);
            var crow = UIBuilder.Row(cloud, 68f);
            UIBuilder.Btn(crow, "-50 TF", () => { sim.AdjustCloud(-50); RefreshAll(); }, null, 27, 68f);
            UIBuilder.Btn(crow, "+50 TF", () => { sim.AdjustCloud(50); RefreshAll(); }, null, 27, 68f);
            UIBuilder.Btn(crow, "+200 TF", () => { sim.AdjustCloud(200); RefreshAll(); }, null, 27, 68f);

            var staff = UIBuilder.CardBox(contentRoot, "👥 团队（月薪合计 " + Fmt.Money(sim.MonthlySalary) + "）");
            for (int i = 0; i < Catalog.Staff.Length; i++)
            {
                int idx = i;
                var st = Catalog.Staff[i];
                int count = idx < S.StaffCounts.Count ? S.StaffCounts[idx] : 0;
                Line(staff, $"{st.Name} ×{count}  月薪 {Fmt.Money(st.Salary)}  {st.Desc}", 28, UIBuilder.TextMain, 56f);
                var row = UIBuilder.Row(staff, 64f);
                UIBuilder.Btn(row, "招聘 " + Fmt.Money(st.HireCost), () => { if (sim.HireStaff(idx)) RefreshAll(); }, null, 27, 64f);
                UIBuilder.Btn(row, "裁撤", () => { if (sim.FireStaff(idx)) RefreshAll(); }, null, 27, 64f);
            }
        }

        void RenderCapital()
        {
            var inv = UIBuilder.CardBox(contentRoot, "🏦 融资");
            foreach (var def in Catalog.Investors)
            {
                bool taken = S.InvestorsTaken.Contains(def.Id);
                bool eligible = sim.InvestorEligible(def);
                Line(inv, $"{def.Name}：{Fmt.Money(def.Amount)} / 出让 {def.Equity:0}%  门槛：{def.Desc}",
                    28, taken ? UIBuilder.TextSub : UIBuilder.TextMain, 62f);
                if (!taken)
                {
                    string id = def.Id;
                    UIBuilder.Btn(inv, eligible ? "接受注资" : "未达门槛",
                        () => { if (sim.TakeInvestment(id)) RefreshAll(); },
                        eligible ? UIBuilder.Accent2 : UIBuilder.CardLight, 28, 70f);
                }
            }

            var ach = UIBuilder.CardBox(contentRoot, "🏅 成就（" + S.Achievements.Count + "）");
            if (S.Achievements.Count == 0) Line(ach, "尚未解锁成就。", 29, UIBuilder.TextSub);
            foreach (var a in S.Achievements) Line(ach, "• " + a, 28, UIBuilder.Warn, 44f);

            var sys = UIBuilder.CardBox(contentRoot, "⚙️ 系统");
            UIBuilder.Btn(sys, "💾 立即存档", () => { SaveSystem.Save(S); ShowToast("已存档。"); }, null, 29, 76f);
            UIBuilder.Btn(sys, "🗑 删除存档并重开", () =>
            {
                SaveSystem.Delete();
                sim = new Simulation(GameState.NewGame());
                sim.OnToast += ShowToast;
                sim.OnEventChoice += ShowEventModal;
                currentTab = "overview";
                RefreshAll();
                ShowToast("新公司成立！");
            }, new Color(0.45f, 0.16f, 0.18f, 1f), 29, 76f);
        }

        void RenderGameOver()
        {
            var card = UIBuilder.CardBox(contentRoot, "💀 游戏结束");
            Line(card, S.GameOverReason, 32, UIBuilder.Bad, 90f);
            Line(card, $"存活 {S.DayCount} 天，发布 {S.Models.Count} 个模型，完成董事会任务 {S.BoardQuestsDone} 个，解锁成就 {S.Achievements.Count} 个。", 30, UIBuilder.TextSub, 90f);
            UIBuilder.Btn(card, "重新创业", () =>
            {
                SaveSystem.Delete();
                sim = new Simulation(GameState.NewGame());
                sim.OnToast += ShowToast;
                sim.OnEventChoice += ShowEventModal;
                currentTab = "overview";
                RefreshAll();
            }, UIBuilder.Accent2, 32, 88f);
        }

        // ================= 事件弹窗 =================
        void ShowEventModal(Simulation.RandomEvent ev)
        {
            if (modalRoot != null) { ev.ApplyB?.Invoke(sim); return; }
            var canvas = FindObjectOfType<Canvas>();
            if (canvas == null) { ev.ApplyB?.Invoke(sim); return; }
            modalRoot = UIBuilder.Panel(canvas.transform, "ModalMask", new Color(0, 0, 0, 0.62f));
            UIBuilder.Stretch(modalRoot.GetComponent<RectTransform>());
            var box = UIBuilder.CardBox(modalRoot.transform, "⚡ " + ev.Title);
            UIBuilder.SetRect(box, new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.68f), Vector2.zero, Vector2.zero);
            Line(box, ev.Body, 31, UIBuilder.TextMain, 110f);
            UIBuilder.Btn(box, ev.OptionA, () => { ev.ApplyA?.Invoke(sim); CloseModal(); }, UIBuilder.Accent2, 29, 84f);
            UIBuilder.Btn(box, ev.OptionB, () => { ev.ApplyB?.Invoke(sim); CloseModal(); }, null, 29, 84f);
        }

        void CloseModal()
        {
            if (modalRoot != null) Destroy(modalRoot);
            modalRoot = null;
            RefreshAll();
        }
    }
}
