# 天启：梦之乡

联机卡牌战棋。老大负责玩法，白雨负责代码。

## 结构

```
Client/                Unity 工程（2022.3.62f3）
  Assets/Scripts/Core/   规则库，纯 C#，不引用 UnityEngine
  Assets/Scripts/View/   表现层
  Assets/Scenes/         场景
Console/               控制台对局
Server/                联机服务端（未开始）
docs/                  规则文档
```

Core 只有一份源码。Unity 通过 asmdef 引用，控制台和服务端通过 csproj 链接编译，不复制文件。

## 构建

```powershell
# 规则库
dotnet build .\TianqiCore.csproj

# 控制台
dotnet run --project .\Console\TianqiConsole.csproj -- <场景>

# 场景名：duel clash precise collide cross large blast thrown trap skill consume four replay html terrain full fighters shield undo diagonal rest movesync ai emotion dream precise2 tagrel damagetag play
```

## Unity

用 Unity Hub 打开 `Client` 目录，版本 2022.3.62f3。

打开后双击 `Assets/Scenes/Battle.unity`，按 Play。

场景没了也不要紧，菜单「天启 / 生成棋盘场景」可以重新生成。

现在能看到 2.5D 灰盒棋盘和双方单位。棋盘把 7×7 铺在 XZ 平面，用正交斜俯视，镜头 yaw 0°、俯角 35°；1v1 先做 1/2 号两个座位，F2 或界面上的「换视角」按钮切视角会绕棋盘中心转 0.5 秒，新局回 1 号。顶部会显示当前镜头 yaw 和俯角。格子和抬高障碍用可受光素色方块 + 运行时方向光做顶面/侧面明暗和投影，不新增底座、地面或美术资源。四个座位只留了相机参数，正式流程未接。规则、手牌和结算流程不变。以上视图改动尚未在 Unity Play 里实测。

手牌是卡片式的：卡面显示类型色带、速度、占哪几个槽，打不出去的牌会压暗。手牌高度按屏高 26%，点击后选中牌在手牌行内展开，右上角同时显示一张完整大卡；鼠标悬停不再弹放大卡，选中移动牌会点亮能走的格子。出完牌点右边「开打」，Esc 取消选择，右键或按钮撤销最后一张。手牌一区上限 10 张，基础牌固定最左边；放不下的牌进二区，可从左下角按钮翻页，翻到后可以直接选中出牌。小回合结束如果情感升级，会弹三选一领梦境牌。

## 当前阶段

第一阶段：规则核心 + 控制台对局 + Unity 2.5D 棋盘灰盒。

未涉及：联机、法师、地形编辑、技能池数据、正式棋盘/单位美术。
