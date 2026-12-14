# 天启：梦之乡

联机卡牌战棋。老大负责玩法，白雨负责代码。

## 结构

```
Assets/Scripts/Core/   规则库，纯 C#，不引用 UnityEngine
Assets/Scripts/View/   表现层（未开始）
Console/               控制台对局，先在这跑通规则
Server/                联机服务端（未开始）
docs/                  规则文档
```

Core 只有一份源码。Unity 通过 asmdef 引用，控制台和服务端通过 csproj 链接编译，不复制文件。

## 构建

```powershell
# 规则库
dotnet build .\TianqiCore.csproj

# 控制台对局
dotnet run --project .\Console\TianqiConsole.csproj
```

## 当前阶段

第一阶段：规则核心 + 控制台热座对局。

暂不涉及 Unity、联机、技能、法师、特殊角色。
