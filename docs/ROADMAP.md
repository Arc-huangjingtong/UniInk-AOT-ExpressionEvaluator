# UniInk 2.0 : 把引擎拆了重装

2.0 是一次**引擎替换** , 不是功能扩张 。 语言不变 、公开 API 不变 、单文件不变 ,
变的是它下面跑的东西 : 从"一张 token 表 + 每轮扫描找最高优先级运算符" , 换成"一遍扫描产出指令 + 栈机执行" 。

## 结果

| 指标 | 1.4 | 2.0 |
|---|---|---|
| 库测试 | 249 / 249 | **249 / 249**（Release + Debug） |
| 示例测试 | 27 / 27 | **27 / 27** |
| 解决方案构建 | 0 警告 | **0 警告** |
| 代码 | 2 685 + 414 = **3 099 行 / 2 文件** | **2 067 + 146 = 2 213 行 / 2 文件**（−29%） |
| `TEST_Arithmetic__UniInk_2_0` | 99.1 µs | **2.31 µs（42.9×）** |
| `TEST_IfStatement__UniInk_2_0` | 103.7 µs | **0.46 µs（226×）** |
| 分配 | 0 B | **0 B** |

数字来自 `Arc.UniInk.Benchmark` , 两个引擎在**同一进程、同一份基准**里跑 ——
1.4 的引擎整体搬到了 `Arc.UniInk.Benchmark/References/UniInk.Legacy/` , 命名空间 `Arc.UniInk.Legacy` , 只用于对照 , 不进包 。

## 架构

```
source ──lexer(就地读,不建表)──▶ Pratt parser ──▶ InkOp[] ──▶ stack machine
                                      │              │              │
                                 优先级爬升      变量变槽位号      switch 派发
                                 常量折叠        常量进指令池      值栈 + 帧
```

| 层 | 做什么 | 行数 |
|---|---|---|
| `InkValue` | 池化值 + getter / setter + `GetResult_*` + 1.4 的运算符重载 | ~300 |
| `InkSlot` | 机器内部的值槽 , struct , 不碰池 | ~120 |
| `InkLexer` | 就地读字符 , 标识符用切片 , 不 `Substring` | ~230 |
| `InkCompiler` | Pratt 优先级爬升 , 直接写指令 ; 名字解析成槽位 ; 常量折叠 | ~380 |
| `InkMachine` | 值栈 + 19 条指令 + 每层独立栈（可重入） | ~290 |
| `InkOperatorMath` | 数值提升 、比较 、字符串/布尔规则 | ~180 |
| `UniInk` | 注册表 、程序缓存 、1.4 的公开入口 | ~200 |

## 删掉的

| 删除 | 它原来负责什么 |
|---|---|
| token 表 + 脏标记协议（`InkSyntaxList` 的内部） | 用一张表模拟求值过程 |
| `ProcessList_Operators` 及 5 个扫描器 | O(n²) 找运算符 、找左右操作数 |
| `InkSyntaxList` 池与位置表 | 求值需要复原 , 于是要 `Recover` |
| `UniInk.Extensions.cs` 整个文件 | `if` / `return` 的独立解释器 —— 现在是 `JumpIfFalse + Return` |
| 运行期"名字 → 字典"查找 | 现在编译期就变成槽位号 |
| `InkOperator` 公开表 | 引擎自己的数据结构 , 仓库里无人使用 |

## 保留的（有意为之）

- **公开 API** : `Evaluate` / `Evaluate_IfStatement` / `EvaluateInt` / `EvaluateBool` /
  `RegisterVariable` / `RegisterFunction` / `InkValue.SetGetter` / `SetSetter` / `GetResult_*` —— 249 个测试一行不改就是证据
- **池 + `Release` 契约** : 本来打算换成结构体 , 但那会破坏 1.4 的取用方式 ; 这一版先保住兼容 ,
  0 分配照旧（基准实测 0 B）
- **两文件** : `UniInk.cs`（引擎 , 必需）+ `UniInk.Extensions.cs`（`RemoveComments` 、类型化读值 , 可选）
- **代码风格** : 4 空格 、`var` 、对齐声明 、`/*====*/` 分区横幅 、` , ` 间距 、逐成员 XML 注释 —— 与 1.4 一致

## 值表示：为什么要 struct

一次算术的旧路径是"池里取一个对象 → 算 → 还两个对象" , 每次池往返约 5 ns , 而一条指令的预算只有约 11 ns 。
把机器的栈换成 `InkSlot`（`Kind` + `Bits` + `Ref` 三个字段的 struct）后 :

| 测量 | 池化对象 | struct |
|---|---|---|
| 同一串指令（200 条） | 5.83 ns / 指令 | **2.04 ns / 指令** |

池只在**边界**出现 : 读一个注册变量、调宿主函数（每个实参一个）、返回结果。算术链完全不碰池 。
这也是 2.0 从 5.5 µs 走到 2.25 µs 的全部原因 。

## 编译器缓存

程序按源码字符串缓存（上限 256 , 超出清空）。 缓存命中时**重放 getter** , 所以每帧求值同一条规则时 ,
副作用语义与第一次一致 。 这是 `if` 基准快 111× 的原因 : 1.4 每次都重新词法 + 解释整段脚本 。

## 遗留问题

| 项 | 说明 |
|---|---|
| Unity 包 | 已随脚本同步（`Runtime/UniInk.cs` + `Runtime/UniInk.Extensions.cs`） |
| `InkValue` 仍是池化类 | 兼容优先 ; 结构体化是 3.0 的题目 , 会破坏 `Release` 契约 |
| 1.4 的门面 API 已删 | `InkSyntaxList` 家族 、`InkValue` 的运算符重载与隐式转换 、`Clone` / `CopyInto` 、
  `UniInk(IDictionary)` 、切片重载 、`UniInkExtensions` —— 2.0 里它们没有职责 , 第三方迁移需改调用点 |

## 参考

- `Arc.UniInk.Benchmark/` : 两引擎 A/B , `dotnet run -c Release --project Arc.UniInk.Benchmark`
- `CHANGELOG.md` : `[2.0.0]` 一节列了全部变更
