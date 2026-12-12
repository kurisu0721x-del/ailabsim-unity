# AI公司经营模拟 · Unity 版

由单文件 HTML 版 v1.0.0（17,081 行）移植的 Unity 工程骨架。核心循环可玩：
立项训练模型 → 上榜 → 会员/API 变现 → 买算力招人 → 融资扩张 → 与对手军备竞赛。

> 诚实说明：HTML 版有 17k 行、上百个系统，Unity 版不可能一比一全搬。
> 本工程移植的是核心循环与主要系统（见下方清单），其余系统留作后续迭代，
> 架构上已按「数据 / 模拟 / 存档 / UI」分层，方便逐个往里加。

## 环境要求

- Unity **2022.3 LTS** 或更高（工程按 2022.3.62f1 标注，更高版本打开会自动升级）
- 打 Android 包需在 Unity Hub 安装编辑器时勾选 **Android Build Support**
  （含 OpenJDK / Android SDK / NDK，不用自己配环境）
- 无第三方插件依赖，只用 UGUI（`Packages/manifest.json` 已声明）

## 打开步骤

1. Unity Hub → 打开（Open）→ 选择本工程文件夹 `AILabSim-Unity`
2. 等待导入完成（首次打开 Unity 会自动生成 Library 与缺失的 ProjectSettings）
3. 新建空场景：File → New Scene（Basic），保存为 `Assets/Scenes/Main.unity`
4. Hierarchy 里右键 → Create Empty，命名 `Game`
5. 选中 `Game`，Inspector → Add Component → 搜索 **`GameUI`** 并添加
6. 点 Play 即可运行。全部 UI（Canvas/顶栏/页签/滚动区/弹窗）由代码运行时生成，
   不需要拖任何 Prefab、不需要摆任何 UI 元素

## Android 打包 APK

1. File → Build Settings → Platform 选 **Android** → Switch Platform
2. Add Open Scenes 把 Main 场景加进构建列表
3. Player Settings：
   - Company Name：`KuriSu`
   - Product Name：`AI公司经营模拟`
   - Package Name：`com.kurisu.ailabsim`
   - Version：`1.0.0`，Bundle Version Code：`1`
   - Minimum API Level：Android 7.0（API 24）或更高
   - Scripting Backend：**IL2CPP**，Target Architectures 只勾 **ARM64**
4. Publishing Settings → Keystore Manager → Create New 建签名密钥
   （密码与 keystore 文件务必保管好，以后更新 APK 必须用同一个签名）
5. Build Settings 点 **Build** 出 `.apk`，传到手机安装；
   手机开 USB 调试连电脑时点 **Build And Run** 自动安装启动
6. 上架 Google Play 需勾选 Build App Bundle 出 `.aab`；TapTap 用 APK 即可

## 已移植系统

| 系统 | 说明 |
|---|---|
| 每日推进 / 速度控制 | 暂停/1x/3x/10x，30 天一月 |
| 模型训练 | 4 种架构（Mini/Pro/Ultra/Thinking，成本对齐原作），算力与架构师加速，发布上榜 |
| 全球榜单 | 21 个初始对手模型（数值对齐原作 INITIAL_COMPETITORS），玩家模型混排 |
| 对手 AI | 存量对手月度迭代 + 大厂周期性发新旗舰锚定榜首，榜单淘汰垫底 |
| 月度经济 | 会员三档（Free/Plus $20/Pro $65，可调价）+ API 收入，薪资/维护/云算力支出，推理溢价 |
| 算力基建 | 10 档 GPU 目录（数值对齐原作 GPU_CATALOG）买卖 + 云算力租用 |
| 团队 | 5 类员工（薪资/效果对齐原作）招聘裁撤 |
| 融资 | 5 轮投资（门槛对齐原作）股权稀释 |
| 董事会任务 | 6 步任务链，奖励现金+声誉 |
| 随机事件 | 弹窗二选一（云涨价/明星研究员/开源宣传/扩建档期/安全审查） |
| 成就 | 8 个里程碑成就 |
| 破产 | 现金为负强制折价融资，多次断裂或股权过低破产结算 |
| 存档 | JSON 存 PlayerPrefs，月度自动存 + 切后台存，损坏存档安全回退 |
| UI | 深色液态玻璃风配色近似原作，6 页签：总览/研发/榜单/变现/基建/资本 |

## 未移植系统（原作有、本版没有）

- 科技树、地区解锁、数据中心区域、基础设施升级
- B2B 合同、赞助、收购（M&A）、IPO 与股价
- 垂直 Agent 应用、具身智能硬件、开源社区（OSS）生态
- 科学挑战/论文、年度颁奖、竞技场对决、基准峰会
- CEO 决策事件链、政策游说与合规认证、市场周期
- 会员子政策/API 政策、推理精度/路由/限流等细项
- 模型微调/融合/退役、开源权重、旗舰指定
- 自定义芯片、算力现货交易、联盟、挖角
- GM 控制台、BGM、主题切换、隐私政策弹窗、开局向导
- 图表（财务曲线等）、液态玻璃真折射特效（UGUI 无 backdrop-filter，本版为配色近似）

## 代码结构

```
Assets/Scripts/
  GameData.cs    静态目录（架构/GPU/员工/投资人）+ 可序列化 GameState
  Simulation.cs  核心模拟：每日推进、训练、月度经济、对手AI、事件、任务、成就、破产
  SaveSystem.cs  JSON + PlayerPrefs 存档
  UIBuilder.cs   纯代码 UGUI 搭建工具与配色
  GameUI.cs      入口 MonoBehaviour：建 Canvas、6 页签渲染、弹窗、主循环
```

## 已知注意点

- 中文显示：使用 Unity 内置字体，Android 上 CJK 字形走系统字体回退，一般正常；
  若个别机型缺字，把一款中文字体放进 `Assets/Resources/` 并在 `UIBuilder.Font` 里优先加载
- 数值平衡：核心公式是按原作结构重写的简化版，未做批量模拟校准，
  难度曲线与原作会有差异，建议 Play 后按手感调 `Simulation.cs` 里的系数
- 本工程在无 Unity 编辑器的环境中编写，代码做了静态自洽检查，
  但未实际编译运行；首次打开如有报错，把 Console 日志发回即可修

## 云构建（无电脑，手机操作）

工程已带 GitHub Actions + GameCI 配置（`.github/workflows/`），GitHub 服务器替你跑 Unity 打包 APK。

### 一次性配置
1. 在 GitHub 新建仓库（公开仓库 Actions 免费额度充足），把本工程全部文件推上去（手机网页上传或 Git 客户端均可）。
2. 仓库 → Actions → 运行 **Acquire activation file**，完成后下载生成的 `.alf` 文件。
3. 打开 https://license.unity3d.com/manual ，上传 `.alf`，下载返回的 `.ulf` 许可证文件（需 Unity 账号，个人版免费）。
4. 仓库 → Settings → Secrets and variables → Actions，添加三个 Secret：
   - `UNITY_LICENSE`：`.ulf` 文件的全部文本内容
   - `UNITY_EMAIL`：Unity 账号邮箱
   - `UNITY_PASSWORD`：Unity 账号密码

### 每次打包
- 仓库 → Actions → **Build Android APK** → Run workflow（或 push 到 main 自动触发）。
- 等构建完成（首次较慢，之后有 Library 缓存），在该次运行页面底部 Artifacts 下载 `AILabSim-APK`，解压得到 APK，传到手机安装。
- 构建时 `Assets/Editor/BuildScript.cs` 会自动建场景、设包名 `com.kurisu.ailabsim`、IL2CPP + ARM64，无需手动搭场景。
- 当前为 debug 签名，可直接安装测试；正式发布需在 workflow 里加 Keystore 相关 Secret 并改签名设置。
