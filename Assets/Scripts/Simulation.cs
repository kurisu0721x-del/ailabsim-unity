using System;
using System.Collections.Generic;
using UnityEngine;

namespace AILabSim
{
    /// <summary>核心模拟：每日推进、训练、月度经济、对手 AI、事件、董事会任务、成就、破产。</summary>
    public class Simulation
    {
        public GameState S;
        readonly System.Random rng = new System.Random();

        public event Action<string> OnToast;                 // 轻提示
        public event Action<RandomEvent> OnEventChoice;      // 需要玩家抉择的事件

        public Simulation(GameState state) { S = state; }

        // ---------- 派生量 ----------
        public float OwnedTf
        {
            get
            {
                float tf = 0;
                for (int i = 0; i < Catalog.Gpus.Length && i < S.GpuCounts.Count; i++)
                    tf += Catalog.Gpus[i].Tf * S.GpuCounts[i];
                return tf;
            }
        }
        public float TotalTf => OwnedTf + S.CloudTf;
        public int StaffOf(string id)
        {
            for (int i = 0; i < Catalog.Staff.Length; i++)
                if (Catalog.Staff[i].Id == id) return i < S.StaffCounts.Count ? S.StaffCounts[i] : 0;
            return 0;
        }
        public double MonthlySalary
        {
            get
            {
                double v = 0;
                for (int i = 0; i < Catalog.Staff.Length && i < S.StaffCounts.Count; i++)
                    v += Catalog.Staff[i].Salary * S.StaffCounts[i];
                return v;
            }
        }
        public double MonthlyMaint
        {
            get
            {
                double v = 0;
                for (int i = 0; i < Catalog.Gpus.Length && i < S.GpuCounts.Count; i++)
                    v += Catalog.Gpus[i].Maint * S.GpuCounts[i];
                return v;
            }
        }
        public AiModel BestModel
        {
            get
            {
                AiModel best = null;
                foreach (var m in S.Models)
                    if (!m.Sunset && (best == null || m.Overall > best.Overall)) best = m;
                return best;
            }
        }
        /// <summary>玩家最好模型在全球综评的名次（无模型返回 999）。</summary>
        public int PlayerBestRank
        {
            get
            {
                var best = BestModel;
                if (best == null) return 999;
                int rank = 1;
                foreach (var c in S.Competitors) if (c.Overall > best.Overall) rank++;
                return rank;
            }
        }
        public string DateText => $"{S.Year}年{S.Month:00}月{S.Day:00}日";

        void Log(string text)
        {
            S.EventLog.Insert(0, new LogEntry { Date = DateText, Text = text });
            if (S.EventLog.Count > 200) S.EventLog.RemoveRange(200, S.EventLog.Count - 200);
        }
        void Toast(string text) { OnToast?.Invoke(text); Log(text); }

        // ---------- 玩家动作 ----------
        public bool StartTraining(string archId)
        {
            if (S.Training != null || S.GameOver) return false;
            var arch = Catalog.Arch(archId);
            if (S.Cash < arch.Cost) { Toast("资金不足，无法立项。"); return false; }
            S.Cash -= arch.Cost;
            S.ModelSerial++;
            S.Training = new TrainingJob
            {
                Name = "NeuralGlass-" + archId.ToUpper() + " v" + S.ModelSerial + ".0",
                Arch = archId,
                Progress = 0f,
                TotalDays = arch.BaseDays,
                CostPaid = arch.Cost
            };
            Log($"立项研发新模型「{S.Training.Name}」（{arch.Label}），投入 {Fmt.Money(arch.Cost)}。");
            return true;
        }

        public void CancelTraining()
        {
            if (S.Training == null) return;
            double refund = S.Training.CostPaid * (1f - S.Training.Progress) * 0.5;
            S.Cash += refund;
            Log($"取消训练「{S.Training.Name}」，回收 {Fmt.Money(refund)}。");
            S.Training = null;
        }

        public bool BuyGpu(int index)
        {
            if (index < 0 || index >= Catalog.Gpus.Length) return false;
            var g = Catalog.Gpus[index];
            if (S.Cash < g.Price) { Toast("资金不足，买不起 " + g.Name); return false; }
            S.Cash -= g.Price;
            while (S.GpuCounts.Count < Catalog.Gpus.Length) S.GpuCounts.Add(0);
            S.GpuCounts[index]++;
            Log($"购入 {g.Name}（+{g.Tf:0} TF），总算力 {TotalTf:0} TF。");
            return true;
        }

        public bool SellGpu(int index)
        {
            if (index < 0 || index >= Catalog.Gpus.Length) return false;
            if (index >= S.GpuCounts.Count || S.GpuCounts[index] <= 0) return false;
            var g = Catalog.Gpus[index];
            S.GpuCounts[index]--;
            S.Cash += g.Price * 0.55;
            Log($"出售 {g.Name}，回收 {Fmt.Money(g.Price * 0.55)}。");
            return true;
        }

        public bool HireStaff(int index)
        {
            if (index < 0 || index >= Catalog.Staff.Length) return false;
            var st = Catalog.Staff[index];
            if (S.Cash < st.HireCost) { Toast("资金不足，无法招聘。"); return false; }
            S.Cash -= st.HireCost;
            while (S.StaffCounts.Count < Catalog.Staff.Length) S.StaffCounts.Add(0);
            S.StaffCounts[index]++;
            Log($"招聘 {st.Name}（现 {S.StaffCounts[index]} 人）。");
            return true;
        }

        public bool FireStaff(int index)
        {
            if (index < 0 || index >= Catalog.Staff.Length) return false;
            if (index >= S.StaffCounts.Count || S.StaffCounts[index] <= 0) return false;
            S.StaffCounts[index]--;
            S.Morale = Mathf.Max(0f, S.Morale - 4f);
            Log($"裁撤 1 名 {Catalog.Staff[index].Name}，士气下降。");
            return true;
        }

        public void AdjustCloud(float deltaTf)
        {
            S.CloudTf = Mathf.Clamp(S.CloudTf + deltaTf, 0f, 20000f);
        }

        public void SetTierPrice(int index, double price)
        {
            if (index < 0 || index >= S.Tiers.Count) return;
            S.Tiers[index].Price = Math.Max(0, price);
        }

        public bool TakeInvestment(string investorId)
        {
            InvestorDef def = null;
            foreach (var d in Catalog.Investors) if (d.Id == investorId) def = d;
            if (def == null || S.InvestorsTaken.Contains(def.Id)) return false;
            if (!InvestorEligible(def)) { Toast("未达到 " + def.Name + " 的投资门槛。"); return false; }
            S.Cash += def.Amount;
            S.Equity = Mathf.Max(1f, S.Equity * (1f - def.Equity / 100f));
            S.InvestorsTaken.Add(def.Id);
            S.Valuation = Math.Max(S.Valuation, def.Amount / (def.Equity / 100.0));
            Toast($"获得 {def.Name} 注资 {Fmt.Money(def.Amount)}，持股稀释至 {S.Equity:0.0}%。");
            return true;
        }

        public bool InvestorEligible(InvestorDef def)
        {
            int models = 0;
            foreach (var m in S.Models) if (!m.Sunset) models++;
            double rev = S.LastMonthly.SubRevenue + S.LastMonthly.ApiRevenue;
            return PlayerBestRank <= def.ReqRank && models >= def.ReqModels && rev >= def.ReqMonthlyRev;
        }

        // ---------- 每日推进 ----------
        public void AdvanceOneDay()
        {
            if (S.GameOver) return;
            S.DayCount++;
            S.Day++;
            if (S.Day > 30)
            {
                S.Day = 1; S.Month++;
                if (S.Month > 12) { S.Month = 1; S.Year++; }
                MonthlySettlement();
            }
            TickTraining();
            S.Hype = Mathf.Max(0f, S.Hype - 0.004f);
            if (rng.NextDouble() < 0.012) TriggerRandomEvent();
            CheckQuest();
            CheckAchievements();
            UpdateValuation();
        }

        void TickTraining()
        {
            var t = S.Training;
            if (t == null) return;
            // 训练速度：算力越多越快（以 120TF 为基准），架构师加速
            float tfFactor = Mathf.Clamp(TotalTf / 120f, 0.35f, 4f);
            float staffFactor = 1f + StaffOf("architect") * 0.12f;
            float moraleFactor = 0.7f + S.Morale / 100f * 0.5f;
            t.Progress += (1f / t.TotalDays) * tfFactor * staffFactor * moraleFactor;
            if (t.Progress >= 1f) FinishTraining();
        }

        void FinishTraining()
        {
            var t = S.Training;
            var arch = Catalog.Arch(t.Arch);
            float staffBonus = StaffOf("scientist") * 8f;
            float jitter = (float)(rng.NextDouble() * 36 - 14);
            float overall = arch.BaseElo + staffBonus + jitter + S.Reputation * 0.15f;
            var m = new AiModel
            {
                Id = "m_" + S.ModelSerial,
                Name = t.Name,
                Arch = t.Arch,
                Overall = overall,
                Frontend = overall + (float)(rng.NextDouble() * 160 - 40),
                Backend = overall + (float)(rng.NextDouble() * 60 - 90),
                Multimodal = overall + StaffOf("mm_res") * 14f + (float)(rng.NextDouble() * 90 - 50),
                ReleaseYear = S.Year,
                ReleaseMonth = S.Month
            };
            S.Models.Add(m);
            S.Training = null;
            S.Hype = Mathf.Clamp01(S.Hype + 0.35f);
            S.Reputation = Mathf.Clamp(S.Reputation + 4f, 0f, 100f);
            Toast($"模型「{m.Name}」发布！综评 Elo {m.Overall:0}，全球第 {PlayerBestRank} 名。");
        }

        // ---------- 月度经济 ----------
        void MonthlySettlement()
        {
            var r = new MonthlyReport();
            var best = BestModel;
            double demand = 0;
            if (best != null)
            {
                // 需求随模型实力、声誉、热度、增长运营增长
                float eloFactor = Mathf.Clamp((best.Overall - 1320f) / 220f, 0.05f, 2.2f);
                demand = 90000 * eloFactor
                       * (0.5 + S.Reputation / 100.0)
                       * (1.0 + S.Hype * 0.8)
                       * (1.0 + StaffOf("growth") * 0.14)
                       * (1.0 + StaffOf("fullstack") * 0.05);
            }
            // 会员：免费层引流，付费层按价格弹性转化
            int freeSubs = (int)(demand * 0.82);
            int plusSubs = (int)(demand * 0.13 * PriceElasticity(S.Tiers[1].Price, 20));
            int proSubs = (int)(demand * 0.05 * PriceElasticity(S.Tiers[2].Price, 65));
            S.Tiers[0].Subs = freeSubs; S.Tiers[0].Revenue = 0;
            S.Tiers[1].Subs = plusSubs; S.Tiers[1].Revenue = plusSubs * S.Tiers[1].Price;
            S.Tiers[2].Subs = proSubs;  S.Tiers[2].Revenue = proSubs * S.Tiers[2].Price;
            r.TotalSubs = freeSubs + plusSubs + proSubs;
            r.PaidSubs = plusSubs + proSubs;
            r.SubRevenue = S.Tiers[1].Revenue + S.Tiers[2].Revenue;
            r.ApiRevenue = best == null ? 0 : demand * 0.9 * (0.6 + S.Reputation / 100.0);

            r.SalaryCost = MonthlySalary;
            r.MaintCost = MonthlyMaint;
            // 推理负载：用户越多越吃算力，自有算力不够的部分走云端溢价
            double inferNeedTf = r.TotalSubs / 900.0 * (best == null ? 0 : Catalog.Arch(best.Arch).InferCostFactor);
            double overflowTf = Math.Max(0, inferNeedTf - OwnedTf);
            double cloudRent = S.CloudTf * 420;                 // 租用云算力月费
            double overflowCost = overflowTf * 950;             // 突发云算力溢价
            float archDiscount = Mathf.Clamp(1f - StaffOf("architect") * 0.06f, 0.6f, 1f);
            r.CloudCost = (cloudRent + overflowCost) * archDiscount;

            r.Net = r.SubRevenue + r.ApiRevenue - r.SalaryCost - r.MaintCost - r.CloudCost;
            S.Cash += r.Net;
            S.LastMonthly = r;
            double rev = r.SubRevenue + r.ApiRevenue;
            if (rev > S.PeakMonthlyRevenue) S.PeakMonthlyRevenue = rev;
            Log($"月度结算：营收 {Fmt.Money(rev)}（会员 {Fmt.Money(r.SubRevenue)} + API {Fmt.Money(r.ApiRevenue)}），" +
                $"支出 {Fmt.Money(r.SalaryCost + r.MaintCost + r.CloudCost)}，净 {Fmt.Money(r.Net)}。");

            TickRivalsMonthly();
            if (S.Cash < 0) HandleInsolvency();
        }

        static double PriceElasticity(double price, double reference)
        {
            if (price <= 0) return 1.6;
            return Math.Pow(reference / price, 0.85);
        }

        void HandleInsolvency()
        {
            // 现金为负：强制折价融资，股权大砍；次数过多或股权过低则破产
            S.BailoutCount++;
            if (S.BailoutCount > 3 || S.Equity < 8f)
            {
                S.GameOver = true;
                S.GameOverReason = "现金流断裂且无人接盘，NeuralGlass Lab 宣告破产。";
                Toast(S.GameOverReason);
                return;
            }
            double raise = 1500000;
            S.Cash += raise;
            S.Equity *= 0.55f;
            S.Reputation = Mathf.Max(0f, S.Reputation - 12f);
            Toast($"现金为负！被迫接受折价融资 {Fmt.Money(raise)}，持股降至 {S.Equity:0.0}%。再断裂几次就破产了。");
        }

        // ---------- 对手 AI ----------
        static readonly string[] RivalOrgs = { "Google", "OpenAI", "Anthropic", "Meta", "xAI", "DeepSeek", "Moonshot", "Alibaba", "Z.ai", "MiniMax" };
        static readonly string[] RivalSuffix = { "Ultra", "Pro", "Max", "Turbo", "Thinking", "Zero", "Prime", "Apex" };

        void TickRivalsMonthly()
        {
            // 存量对手缓慢迭代
            foreach (var c in S.Competitors)
            {
                float drift = (float)(rng.NextDouble() * 3.2 - 0.7);
                c.Overall += drift;
                c.Frontend += drift * 0.9f;
                c.Backend += drift * 0.8f;
                c.Multimodal += drift * 0.85f;
            }
            // 约每 3 个月一家大厂发新旗舰，锚定当前榜首附近
            if (rng.NextDouble() < 0.34)
            {
                float top = 1400f;
                foreach (var c in S.Competitors) top = Math.Max(top, c.Overall);
                var best = BestModel;
                if (best != null) top = Math.Max(top, best.Overall);
                string org = RivalOrgs[rng.Next(RivalOrgs.Length)];
                string name = org + " " + RivalSuffix[rng.Next(RivalSuffix.Length)] + " " +
                              (3 + rng.Next(5)) + "." + rng.Next(10);
                float elo = top + (float)(rng.NextDouble() * 26 - 12);
                S.Competitors.Add(new Competitor
                {
                    Name = name, Org = org, Overall = elo,
                    Frontend = elo + (float)(rng.NextDouble() * 140 - 30),
                    Backend = elo + (float)(rng.NextDouble() * 40 - 80),
                    Multimodal = elo + (float)(rng.NextDouble() * 70 - 40)
                });
                // 榜单只保留前 40，淘汰垫底
                S.Competitors.Sort((a, b) => b.Overall.CompareTo(a.Overall));
                if (S.Competitors.Count > 40) S.Competitors.RemoveRange(40, S.Competitors.Count - 40);
                S.LatestRivalNews = $"{org} 发布新模型 {name}，综评 Elo {elo:0}！";
                Toast("对手动态：" + S.LatestRivalNews);
            }
        }

        // ---------- 随机事件 ----------
        public class RandomEvent
        {
            public string Title; public string Body;
            public string OptionA; public string OptionB;
            public Action<Simulation> ApplyA; public Action<Simulation> ApplyB;
        }

        void TriggerRandomEvent()
        {
            var pool = new List<RandomEvent>
            {
                new RandomEvent {
                    Title = "云厂商涨价", Body = "主力云厂商宣布算力价格上调，是否紧急锁定长期折扣？",
                    OptionA = "锁定折扣 (-$350K，获赠 1 套 RTX 5090)", OptionB = "观望",
                    ApplyA = s => { s.S.Cash -= 350000; s.S.GpuCounts[0]++; s.Log("锁定长期云算力折扣，新增 1 套 RTX 5090 节点。"); },
                    ApplyB = s => s.Log("决定观望云厂商涨价。")
                },
                new RandomEvent {
                    Title = "明星研究员跳槽意向", Body = "一位顶级研究员主动联系，签约金不菲但能大幅提升团队。",
                    OptionA = "重金签下 (-$500K，科学家+1，士气+10)", OptionB = "婉拒",
                    ApplyA = s => { s.S.Cash -= 500000; s.S.StaffCounts[0]++; s.S.Morale = Mathf.Min(100f, s.S.Morale + 10f); s.Log("签下明星研究员，团队士气大振。"); },
                    ApplyB = s => s.Log("婉拒了明星研究员。")
                },
                new RandomEvent {
                    Title = "开源社区热议", Body = "社区在讨论你的模型，顺势做一波开源宣传？",
                    OptionA = "投入宣传 (-$120K，声誉+8，热度上升)", OptionB = "低调处理",
                    ApplyA = s => { s.S.Cash -= 120000; s.S.Reputation = Mathf.Min(100f, s.S.Reputation + 8f); s.S.Hype = Mathf.Clamp01(s.S.Hype + 0.25f); s.Log("开源宣传效果显著，声誉提升。"); },
                    ApplyB = s => s.Log("低调处理社区热议。")
                },
                new RandomEvent {
                    Title = "数据中心扩建档期", Body = "机房扩建档期空出一个名额，吃下可立刻扩算力。",
                    OptionA = "吃下档期 (-$650K，H200+1，RTX5090+1)", OptionB = "放弃",
                    ApplyA = s => { s.S.Cash -= 650000; s.S.GpuCounts[1]++; s.S.GpuCounts[0]++; s.Log("抢下扩建档期，算力飙升。"); },
                    ApplyB = s => s.Log("放弃数据中心扩建档期。")
                },
                new RandomEvent {
                    Title = "安全审查", Body = "监管部门例行审查，配合整改需要投入合规成本。",
                    OptionA = "积极整改 (-$200K，声誉+4)", OptionB = "敷衍应对（声誉-6）",
                    ApplyA = s => { s.S.Cash -= 200000; s.S.Reputation = Mathf.Min(100f, s.S.Reputation + 4f); s.Log("通过安全审查，口碑提升。"); },
                    ApplyB = s => { s.S.Reputation = Mathf.Max(0f, s.S.Reputation - 6f); s.Log("审查应对敷衍，声誉受损。"); }
                },
            };
            var ev = pool[rng.Next(pool.Count)];
            if (OnEventChoice != null) OnEventChoice.Invoke(ev);
            else ev.ApplyB?.Invoke(this); // 无 UI 时默认保守选项
        }

        // ---------- 董事会任务 / 成就 / 估值 ----------
        void CheckQuest()
        {
            var q = S.ActiveQuest;
            if (q == null) return;
            bool done = false;
            double rev = S.LastMonthly.SubRevenue + S.LastMonthly.ApiRevenue;
            switch (q.Type)
            {
                case "models": done = S.Models.Count >= q.Target; break;
                case "revenue": done = rev >= q.Target; break;
                case "rank": done = PlayerBestRank <= q.Target; break;
            }
            if (!done) return;
            S.Cash += q.RewardCash;
            S.Reputation = Mathf.Clamp(S.Reputation + q.RewardRep, 0f, 100f);
            S.BoardQuestsDone++;
            Toast($"董事会任务完成「{q.Title}」，奖励 {Fmt.Money(q.RewardCash)}。");
            int idx = S.BoardQuestsDone;
            S.ActiveQuest = idx < GameState.QuestChain.Length ? GameState.QuestChain[idx] : null;
        }

        void CheckAchievements()
        {
            void Unlock(string id, string name)
            {
                if (S.Achievements.Contains(id)) return;
                S.Achievements.Add(id);
                Toast("成就解锁：" + name);
            }
            if (S.Models.Count >= 1) Unlock("first_model", "首个模型发布");
            if (S.Models.Count >= 5) Unlock("five_models", "模型矩阵成型（5 个）");
            if (PlayerBestRank <= 10) Unlock("top10", "全球前十");
            if (PlayerBestRank == 1) Unlock("champion", "登顶全球第一");
            if (S.PeakMonthlyRevenue >= 1000000) Unlock("rev_1m", "月营收破百万");
            if (S.Cash >= 50000000) Unlock("cash_50m", "现金储备 $50M");
            if (TotalTf >= 5000) Unlock("tf_5000", "算力巨头（5000 TF）");
            if (S.InvestorsTaken.Count >= 3) Unlock("funded", "资本宠儿（三轮融资）");
        }

        void UpdateValuation()
        {
            double rev = S.LastMonthly.SubRevenue + S.LastMonthly.ApiRevenue;
            double byRevenue = rev * 12 * 9;
            double byAssets = Math.Max(0, S.Cash) * 1.2 + OwnedTf * 9000;
            double rankBonus = PlayerBestRank >= 999 ? 0 : Math.Max(0, 22 - PlayerBestRank) * 2500000;
            S.Valuation = Math.Max(1000000, Math.Max(byRevenue, byAssets) + rankBonus);
        }
    }

    public static class Fmt
    {
        public static string Money(double v)
        {
            string sign = v < 0 ? "-" : "";
            v = Math.Abs(v);
            if (v >= 1e9) return sign + "$" + (v / 1e9).ToString("0.00") + "B";
            if (v >= 1e6) return sign + "$" + (v / 1e6).ToString("0.00") + "M";
            if (v >= 1e3) return sign + "$" + (v / 1e3).ToString("0.0") + "K";
            return sign + "$" + v.ToString("0");
        }
        public static string Num(double v)
        {
            if (v >= 1e6) return (v / 1e6).ToString("0.00") + "M";
            if (v >= 1e3) return (v / 1e3).ToString("0.0") + "K";
            return v.ToString("0");
        }
    }
}
