using System;
using System.Collections.Generic;

namespace AILabSim
{
    // ---------- 静态目录（数值对齐 HTML 版 v1.0.0） ----------

    [Serializable]
    public class ArchDef
    {
        public string Id; public string Label; public double Cost;
        public int BaseDays; public float BaseElo; public float InferCostFactor;
        public ArchDef(string id, string label, double cost, int days, float elo, float infer)
        { Id = id; Label = label; Cost = cost; BaseDays = days; BaseElo = elo; InferCostFactor = infer; }
    }

    [Serializable]
    public class GpuDef
    {
        public string Id; public string Name; public float Tf; public double Price; public double Maint;
        public GpuDef(string id, string name, float tf, double price, double maint)
        { Id = id; Name = name; Tf = tf; Price = price; Maint = maint; }
    }

    [Serializable]
    public class StaffDef
    {
        public string Id; public string Name; public double Salary; public double HireCost; public string Desc;
        public StaffDef(string id, string name, double salary, double hire, string desc)
        { Id = id; Name = name; Salary = salary; HireCost = hire; Desc = desc; }
    }

    [Serializable]
    public class InvestorDef
    {
        public string Id; public string Name; public double Amount; public float Equity;
        public int ReqRank; public int ReqModels; public double ReqMonthlyRev; public string Desc;
        public InvestorDef(string id, string name, double amt, float eq, int rank, int models, double rev, string desc)
        { Id = id; Name = name; Amount = amt; Equity = eq; ReqRank = rank; ReqModels = models; ReqMonthlyRev = rev; Desc = desc; }
    }

    public static class Catalog
    {
        public static readonly ArchDef[] Arches =
        {
            new ArchDef("mini",     "Mini 轻量",        280000,  14, 1385f, 0.6f),
            new ArchDef("pro",      "Pro 主力",         650000,  30, 1455f, 1.0f),
            new ArchDef("ultra",    "Ultra 旗舰",       1600000, 55, 1505f, 1.6f),
            new ArchDef("thinking", "Thinking 深度思考", 1200000, 45, 1492f, 1.35f),
        };

        public static readonly GpuDef[] Gpus =
        {
            new GpuDef("rtx5090",    "RTX 5090 16卡推理节点",   45f,   180000,   6500),
            new GpuDef("h200",       "H200 8卡 NVLink 机架",    120f,  480000,   18000),
            new GpuDef("b200",       "B200 Liquid SuperPOD",    360f,  1350000,  46000),
            new GpuDef("mi450x",     "MI450X 开放互联集群",      520f,  1750000,  58000),
            new GpuDef("b300_rack",  "B300 Ultra 液冷机柜",     760f,  2650000,  82000),
            new GpuDef("datacenter", "自建万卡液冷超算中心",     1100f, 3900000,  115000),
            new GpuDef("tpu_pod",    "TPU v7 光互连专用 Pod",   1750f, 6100000,  165000),
            new GpuDef("fusion_dc",  "核能直供十万卡超算阵",     3400f, 11800000, 260000),
            new GpuDef("rubin_r200", "NVIDIA Rubin R200 NVL144", 5200f, 18500000, 340000),
            new GpuDef("photonic_q", "光子量子混合超算矩阵",     8500f, 32000000, 460000),
        };

        public static readonly StaffDef[] Staff =
        {
            new StaffDef("scientist", "AI 算法科学家",       26000, 35000, "模型基础 Elo +8/人"),
            new StaffDef("architect", "分布式系统架构师",     24000, 30000, "训练速度 +12%/人，推理成本 -6%/人"),
            new StaffDef("mm_res",    "多模态研究员",         25000, 32000, "多模态分 +14/人"),
            new StaffDef("fullstack", "前后端全栈工程师",     18000, 22000, "留存与体验提升"),
            new StaffDef("growth",    "产品增长与生态运营",   16000, 18000, "会员转化 +14%/人"),
        };

        public static readonly InvestorDef[] Investors =
        {
            new InvestorDef("angel",      "星云天使基金 (Seed)",       2000000,  10f, 999, 1, 0,       "发布首个模型即可"),
            new InvestorDef("seriesA",    "红杉未来资本 (Series A)",   6500000,  14f, 18,  1, 50000,   "综评前18 + 月营收 $50K"),
            new InvestorDef("seriesB",    "A17Z 曜谷领投 (Series B)",  18000000, 15f, 10,  2, 350000,  "综评前10 + 月营收 $350K"),
            new InvestorDef("cloud_strat","巨擘云战略投资",            32000000, 12f, 6,   2, 1000000, "综评前6 + 月营收 $1M"),
            new InvestorDef("sovereign",  "主权 AI 超级基金 (Series C)",75000000,15f, 3,   3, 3000000, "全球前三 + 月营收 $3M"),
        };

        public static ArchDef Arch(string id)
        {
            foreach (var a in Arches) if (a.Id == id) return a;
            return Arches[1];
        }
    }

    // ---------- 运行时状态（全部可 JsonUtility 序列化） ----------

    [Serializable]
    public class AiModel
    {
        public string Id = "";
        public string Name = "";
        public string Arch = "pro";
        public float Overall; public float Frontend; public float Backend; public float Multimodal;
        public int ReleaseYear; public int ReleaseMonth;
        public bool OpenWeight;
        public bool Sunset;
    }

    [Serializable]
    public class TrainingJob
    {
        public string Name = "";
        public string Arch = "pro";
        public float Progress;          // 0..1
        public float TotalDays = 30f;
        public double CostPaid;
    }

    [Serializable]
    public class Competitor
    {
        public string Name = "";
        public string Org = "";
        public float Overall; public float Frontend; public float Backend; public float Multimodal;
    }

    [Serializable]
    public class Tier
    {
        public string Id = ""; public string Name = "";
        public double Price; public int Subs; public double Revenue;
    }

    [Serializable]
    public class BoardQuest
    {
        public string Id = ""; public string Title = ""; public string Type = "";
        public double Target; public double RewardCash; public float RewardRep;
    }

    [Serializable]
    public class LogEntry
    {
        public string Date = ""; public string Text = "";
    }

    [Serializable]
    public class MonthlyReport
    {
        public double SubRevenue; public double ApiRevenue;
        public double SalaryCost; public double MaintCost; public double CloudCost;
        public double Net; public int TotalSubs; public int PaidSubs;
    }

    [Serializable]
    public class GameState
    {
        public string CompanyName = "NeuralGlass Lab";
        public int Year = 2026; public int Month = 12; public int Day = 1;
        public int DayCount;
        public double Cash = 2500000;
        public double Valuation = 8000000;
        public float Equity = 100f;
        public float Reputation = 25f;
        public float Morale = 80f;
        public float Hype;                       // 0..1 热度
        public int Speed = 1;                    // 0 暂停 / 1 / 3 / 10
        public bool GameOver;
        public string GameOverReason = "";
        public int BailoutCount;

        public List<int> GpuCounts = new List<int>();     // 与 Catalog.Gpus 对齐
        public List<int> StaffCounts = new List<int>();   // 与 Catalog.Staff 对齐
        public float CloudTf;                             // 租用云算力 TF

        public List<AiModel> Models = new List<AiModel>();
        public TrainingJob Training;                      // null = 无训练
        public List<Competitor> Competitors = new List<Competitor>();
        public List<Tier> Tiers = new List<Tier>();
        public List<string> InvestorsTaken = new List<string>();
        public List<string> Achievements = new List<string>();
        public BoardQuest ActiveQuest;
        public int BoardQuestsDone;
        public MonthlyReport LastMonthly = new MonthlyReport();
        public double PeakMonthlyRevenue;
        public string LatestRivalNews = "各大厂与新锐 AI 实验室正在持续迭代新模型...";
        public List<LogEntry> EventLog = new List<LogEntry>();
        public int ModelSerial;

        public static GameState NewGame()
        {
            var s = new GameState();
            for (int i = 0; i < Catalog.Gpus.Length; i++) s.GpuCounts.Add(0);
            s.GpuCounts[1] = 1; // 开局 1 套 H200
            // scientist 1, architect 0, mm_res 0, fullstack 1, growth 1
            s.StaffCounts = new List<int> { 1, 0, 0, 1, 1 };
            s.Tiers = new List<Tier>
            {
                new Tier { Id = "t_free", Name = "Free 免费探索版",   Price = 0 },
                new Tier { Id = "t_plus", Name = "Plus 个人会员",     Price = 20 },
                new Tier { Id = "t_pro",  Name = "Pro 旗舰无限版",    Price = 65 },
            };
            s.Competitors = InitialCompetitors();
            s.ActiveQuest = QuestChain[0];
            s.EventLog.Add(new LogEntry
            {
                Date = "2026年12月01日",
                Text = "NeuralGlass Lab 正式成立！启动资金 $2.50M 与 1 套 H200 机架已就绪，去「研发」启动首个模型吧！"
            });
            return s;
        }

        public static readonly BoardQuest[] QuestChain =
        {
            new BoardQuest { Id = "q_1", Title = "发布首个自研 AI 模型并上线商业化", Type = "models",  Target = 1,       RewardCash = 450000,  RewardRep = 6 },
            new BoardQuest { Id = "q_2", Title = "月营收突破 $100K",               Type = "revenue", Target = 100000,  RewardCash = 600000,  RewardRep = 5 },
            new BoardQuest { Id = "q_3", Title = "任意模型进入全球综评前 15",       Type = "rank",    Target = 15,      RewardCash = 1000000, RewardRep = 8 },
            new BoardQuest { Id = "q_4", Title = "累计发布 3 个模型",              Type = "models",  Target = 3,       RewardCash = 1200000, RewardRep = 6 },
            new BoardQuest { Id = "q_5", Title = "月营收突破 $1M",                 Type = "revenue", Target = 1000000, RewardCash = 3000000, RewardRep = 10 },
            new BoardQuest { Id = "q_6", Title = "登顶全球综评第一",               Type = "rank",    Target = 1,       RewardCash = 10000000,RewardRep = 20 },
        };

        static List<Competitor> InitialCompetitors()
        {
            // 对齐 HTML 版 INITIAL_COMPETITORS（21 个对手模型）
            var raw = new[]
            {
                new object[]{"Gemini 4 Carbon (High)","Google",1528f,1746f,1307f,1540f},
                new object[]{"Gemini 4 Argon","Google",1520f,1726f,1290f,1525f},
                new object[]{"Claude Fable 5.2 (xHigh)","Anthropic",1515f,1817f,1494f,1475f},
                new object[]{"Claude Opus 5.5 (Max)","Anthropic",1509f,1814f,1398f,1485f},
                new object[]{"Claude Opus 4.6 Thinking","Anthropic",1504f,1711f,1350f,1455f},
                new object[]{"GPT-6 Astra (Max)","OpenAI",1502f,1773f,1277f,1515f},
                new object[]{"Gemini 4 Neon","Google",1498f,1742f,1317f,1510f},
                new object[]{"Claude Sonnet 5.5 (xHigh)","Anthropic",1495f,1772f,1289f,1468f},
                new object[]{"Llama 4.5 Maverick","Meta",1491f,1677f,1245f,1460f},
                new object[]{"GPT-6.1 Sol","OpenAI",1488f,1767f,1260f,1488f},
                new object[]{"Grok 4.20 Beta1","xAI",1479f,1657f,1235f,1448f},
                new object[]{"DeepSeek-V4.1","DeepSeek",1471f,1671f,1258f,1420f},
                new object[]{"Kimi K3.1 Pro","Moonshot",1468f,1684f,1238f,1440f},
                new object[]{"Qwen 3.5 Max","Alibaba",1462f,1657f,1230f,1452f},
                new object[]{"ERNIE 5.1","Baidu",1450f,1638f,1215f,1445f},
                new object[]{"MiniMax-M4","MiniMax",1446f,1720f,1222f,1442f},
                new object[]{"GLM-5.4","Z.ai",1442f,1645f,1216f,1430f},
                new object[]{"Mistral Medium 3.5","Mistral",1434f,1622f,1208f,1408f},
                new object[]{"Command R+ 2026","Cohere",1424f,1604f,1196f,1392f},
                new object[]{"Llama 4.2 70B","Meta",1414f,1588f,1184f,1380f},
                new object[]{"Yi-Lightning 2","01.AI",1404f,1572f,1172f,1368f},
            };
            var list = new List<Competitor>();
            foreach (var r in raw)
                list.Add(new Competitor
                {
                    Name = (string)r[0], Org = (string)r[1],
                    Overall = (float)r[2], Frontend = (float)r[3],
                    Backend = (float)r[4], Multimodal = (float)r[5]
                });
            return list;
        }
    }
}
