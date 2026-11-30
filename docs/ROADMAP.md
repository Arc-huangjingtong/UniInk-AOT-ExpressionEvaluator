# UniInk 2.0 : 把引擎拆了重装

2.0 是一次**引擎替换** , 不是功能扩张 。 语言不变 、公开 API 不变 、单文件不变 ,
变的是它下面跑的东西 : 从"一张 token 表 + 每轮扫描找最高优先级运算符" , 换成"一遍扫描产出指令 + 栈机执行" 。

## 结果

| 指标 | 1.4 | 2.0 |
|---|---|---|
| 库测试 | 249 / 249 | **249 / 249**（Release + Debug） |
| 示例测试 | 27 / 27 | **27 / 27** |
| 解决方案构建 | 0 警告 | **0 警告** |
| 代码 | 2 685 + 414 = **3 099 行 / 2 文件** | **1 978 行 / 1 文件**（−36%） |
| `TEST_Arithmetic__UniInk` | 100.6 µs | **5.53 µs（18.2×）** |
| `TEST_Arithmetic__UniInk_Compiled` | 93.3 µs | **5.38 µs（17.3×）** |
| `TEST_IfStatement__UniInk` | 105.8 µs | **0.87 µs（121×）** |
| 分配 | 0 B | **0 B** |

数字来自 `Arc.UniInk.Benchmark` , 两个引擎在**同一进程、同一份基准**里跑 ——
1.4 的引擎整体搬到了 `Arc.UniInk.Benchmark/Legacy/` , 命名空间 `Arc.UniInk.Legacy` , 只用于对照 , 不进包 。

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
  `CompileLexerAndFill` + `ExecuteProcess` + `Recover` / `RegisterVariable` / `RegisterFunction` /
  `InkValue.SetGetter` / `SetSetter` / `GetResult_*` / 隐式转换 —— 249 个测试一行不改就是证据
- **池 + `Release` 契约** : 本来打算换成结构体 , 但那会破坏 1.4 的取用方式 ; 这一版先保住兼容 ,
  0 分配照旧（基准实测 0 B）
- **单文件** : 2.0 只有 `Arc.UniInk/UniInk.cs`
- **代码风格** : 4 空格 、`var` 、对齐声明 、`/*====*/` 分区横幅 、` , ` 间距 、逐成员 XML 注释 —— 与 1.4 一致

## 编译器缓存

程序按源码字符串缓存（上限 256 , 超出清空）。 缓存命中时**重放 getter** , 所以每帧求值同一条规则时 ,
副作用语义与第一次一致 。 这是 `if` 基准快 111× 的原因 : 1.4 每次都重新词法 + 解释整段脚本 。

## 遗留问题

| 项 | 说明 |
|---|---|
| Unity 包里还是 1.4 引擎 | 需要决定 : 把新文件复制进 UPM（现在就做得到） , 还是等一次 Unity 侧验证 |
| `InkValue` 仍是池化类 | 兼容优先 ; 结构体化是 3.0 的题目 , 会破坏 `Release` 契约 |
| `InkOperator` / `InkSyntaxList` 内部成员 | 公开 API 里少了 , 仓库无引用 , 第三方若曾用过需要迁移说明 |

## 参考

- `Arc.UniInk.Benchmark/` : 两引擎 A/B , `dotnet run -c Release --project Arc.UniInk.Benchmark`
- `CHANGELOG.md` : `[2.0.0]` 一节列了全部变更
