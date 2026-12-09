<div style="text-align:center">
  <img src="Arc.UniInk.Assets/UniInk_ReadmeHeader.jpg" alt="UniInk Header" style="width:100%;height:auto;"/>
</div>


https://github.com/user-attachments/assets/a8727d28-4e94-486b-a7e2-cc3f982d8947


# ✒️ UniInk - AOT Expression Evaluator

> AOT-friendly, zero-allocation C#-style **expression & mini-script evaluator** for Unity IL2CPP and .NET.

![Stars Num](https://img.shields.io/github/stars/Arc-huangjingtong/UniInk-AOT-ExpressionEvaluator?style=social&logo=github)
![Forks Num](https://img.shields.io/github/forks/Arc-huangjingtong/UniInk-AOT-ExpressionEvaluator?style=social&logo=github)
![License  ](https://img.shields.io/badge/license-MIT-yellow)
![Version  ](https://img.shields.io/badge/version-3.0.0-green)
![C#       ](https://img.shields.io/badge/CSharp-9.0%2B-blue)
![Platforms](https://img.shields.io/badge/platforms-Android%20|%20Windows%20|%20(ios)-lightgrey)
---

# 😀Start

> Targets `netstandard2.0` and `netstandard2.1` — one package , consumed by .NET Framework 4.6.1+ , .NET Core 3.0+ / .NET 5-10 , and Unity ( the `netstandard2.0` build also covers Unity versions older than 2021.2 ) .

### Option A : NuGet ( .NET )

```bash
dotnet add package Arc.UniInk
```

### Option B : Unity Package Manager ( Unity 2021.3+ )

`Window > Package Manager > + > Add package from git URL` :

```
https://github.com/Arc-huangjingtong/UniInk-AOT-ExpressionEvaluator.git?path=Unity/Packages/com.arc.uniink
```

The package ships the sources ( not a dll ) plus a sample : **Window > Package Manager > UniInk > Samples > Import** .

Offline / air-gapped ? Download `com.arc.uniink-<version>.tgz` from the
[releases](https://github.com/Arc-huangjingtong/UniInk-AOT-ExpressionEvaluator/releases) and use
`Window > Package Manager > + > Add package from tarball...` .

### Option B2 : classic `.unitypackage` ( Unity 2019+ )

No package manager needed : grab `Arc.UniInk-<version>.unitypackage` from the releases and double click it
( or `Assets > Import Package > Custom Package...` ) . It imports into `Assets/Arc.UniInk/` and works on any
Unity version that can compile C# 9 , i.e. 2021.3+ for the current sources .
Pick **either** this or the UPM package — importing both would compile the same classes twice .

### Option C : Download [UniInk.cs](https://github.com/Arc-huangjingtong/UniInk-AOT-ExpressionEvaluator/blob/main/Arc.UniInk/UniInk.cs) is Enough !

> Optional : also grab [UniInk.Extensions.cs](https://github.com/Arc-huangjingtong/UniInk-AOT-ExpressionEvaluator/blob/main/Arc.UniInk/UniInk.Extensions.cs) if you want `RemoveComments` or the typed `EvaluateInt` / `EvaluateBool` helpers . The evaluator does not need it : `if / else` is compiled to jumps inside `UniInk.cs` .

Both files live in the `Arc.UniInk` namespace, so remember to add `using Arc.UniInk;`.

# 📝RoadMap

> The items below come from suggestions in the issues — open one if you miss something.

**Done**

- [x] Readable single-file implementation , 200+ test cases and CI
- [x] Thread-safe evaluation ( per-thread context , no shared runtime state )
- [x] NuGet package ( `Arc.UniInk` ) , `netstandard2.0` + `netstandard2.1`
- [x] C# style numeric promotion , one `InkSyntaxException` with the failing position
- [x] `if / else` statement support ( compiled to jumps , no extension file needed )
- [x] Zero boxing and zero allocation on the common path

**Next**

- [ ] Zero-allocation regression tests in CI
- [ ] Move the tests out of `Arc.UniInk.Benchmark` into their own project
- [ ] Unity package ( UPM ) support

**Maybe**

- [ ] `while` loops , arrays / indexers , string interpolation
- [ ] Serializable functions
- [ ] More numeric types ( `decimal` )


# ✨Features

- ### [UniInk.cs](Arc.UniInk/UniInk.cs) is a single file, you can download/copy the file and put it in your project. Everything the engine needs is there.
- ### [UniInk.Extensions.cs](Arc.UniInk/UniInk.Extensions.cs) is optional : `RemoveComments` and the typed helpers.
- ### You can easy to extend the operator and function and more,because the code is clear and simple( about 1900 lines )
- ### The performance is very good, the GC is 0 and the boxing is 0.

| Method                               | Mean        | Error      | StdDev     | Ratio  | Allocated |
|------------------------------------- |------------:|-----------:|-----------:|-------:|----------:|
| UniInk · evaluate ( compile + run )  |   11.484 us | 0.2206 us  | 0.3164 us  |   1.00 |         - |
| UniInk · run only                    |    1.972 us | 0.0182 us  | 0.0162 us  |   0.17 |         - |
| ParsecSharp                          |  267.991 us | 5.2086 us  | 7.7960 us  |  23.34 | 1686898 B |
| CodingSeb.ExpressionEvaluator        |  618.269 us | 1.8836 us  | 1.6697 us  |  53.69 | 2175125 B |
| Sprache.Calc                         |  713.715 us | 6.6381 us  | 5.8845 us  |  61.97 | 4423525 B |

Two rows , because the two shapes are not comparable :

- **evaluate** compiles and runs in one call , the shape every other row is measured in . `Evaluate` is the call .
- **run only** is the same four expressions compiled once before the loop : `var rule = ink.Compile(source);` then
  `rule.Run()` . Nothing is allocated on either row .

The `if` benchmark runs the same four expressions wrapped in their own `if` : **10.36 us** evaluate ,
**0.26 us** run only , 0 B on both .

Run it yourself : `dotnet run -c Release --project Arc.UniInk.Benchmark` .

summary : UniInk is fast , and UniInk support more features. would you like to try it?

## 🧵 Threading

- ### Each thread owns its own machine stack , and a running evaluation writes nothing on the instance , so the same
  interpreter and the same compiled program may be used from several threads
- ### Both models are supported
```csharp
// A. one interpreter per thread
Parallel.For(0, 8, _ =>
{
    var ink = new UniInk();
    ink.Evaluate("1 + 2 * 3");
});

// B. one interpreter shared by several threads
var shared = new UniInk();
shared.RegisterFunction("SUM", args => InkValue.Int(args.Int(0) + args.Int(1) + args.Int(2)));

Parallel.For(0, 8, _ => shared.Evaluate("SUM(1, 2, 3) + 1"));
```
- ### Constraints
  - Register functions / variables **before** compiling : a program is a snapshot of the name space , and registration
    itself is not synchronized
  - Functions and variables belong to the instance that registered them ( there is no global function table )
  - A registered getter / setter , and any plain `object` you store in an `InkValue` , stay your own responsibility
  - `var` variables ( `var a = 1` ) live for one `Evaluate` call only
- ### A registered function may evaluate again ( reentrant call ) on the same instance
```csharp
ink.RegisterFunction("NEST", _ => ink.Evaluate("1 + 1"));
ink.Evaluate("NEST(1) + 3"); // 5
```
- ### `InkValue` is a struct : nothing to release , and a result can be copied or stored freely
- ### `Evaluate` compiles on every call ; a rule evaluated in a loop is compiled once and run
```csharp
var rule = ink.Compile("hp > 0");     // once , at load time
if (rule.Run().GetResult_Bool())      // every frame , no allocation
{
    ...
}
```


## 🔢 Type rules

- ### Numeric promotion is implicit , C# style : `int` -> `single` -> `double` , and `char` promotes to `int`
```csharp
ink.Evaluate("1 + 1.5");       // double 2.5
ink.Evaluate("1 + 1.5f");      // single 2.5
ink.Evaluate("1.5f + 2.5");    // double 4
ink.Evaluate("'a' + 1");       // int 98
ink.Evaluate("1 == 1.0");      // true
ink.Evaluate("-1.5");          // double -1.5
```
- ### Integer division stays integer
```csharp
ink.Evaluate("7 / 2");         // int 3
ink.Evaluate("7 / 2.0");       // double 3.5
```
- ### No implicit conversion for the other types
  - `bool` / `string` / `object` never take part in the promotion : `1 + true` throws `InkSyntaxException`
  - string concatenation only joins two strings : `"a" + "b"` works , `"a" + 1` throws
  - integer overflow is not checked ( the arithmetic is the runtime one )


## ❗ Errors

Every syntax or evaluation failure throws `InkSyntaxException`, and the exception carries where it happened :

```csharp
try
{
    ink.Evaluate("1 + true");
}
catch (InkSyntaxException exception)
{
    Console.WriteLine(exception.Message);  // operator [+] is not defined for [Int32] and [Boolean] at 2 in "1 + true"
    Console.WriteLine(exception.Position); // 2   ( zero based character index , -1 when unknown )
    Console.WriteLine(exception.Expression); // 1 + true
}
```

`exception.ToString()` prints the message , the expression , and a caret under the failing character :

```
InkSyntaxException: operator [+] is not defined for [Int32] and [Boolean] at 2 in "1 + true"
1 + true
  ^
```

Division by zero , an unknown identifier , a duplicate variable declaration , a malformed `if` statement and every other evaluation failure use the same type .

## Evaluate Expression

- ### ✨Support Arithmetic Operations ( Easy extend Operator )

```csharp

// 1. Create a new instance of the interpreter 
var ink = new UniInk();
// 2. Evaluate the expression , it returns a value type
var res1 = ink.Evaluate("+9 * (1+1 + 1 + 1 + 1+1+1)");
// 3. Get the result with the type you want, the result is 63
Console.WriteLine(res1.ValueInt); 

// PS : the value is a struct , so the whole call is 0 GC and 0 Boxing
//      and there is nothing to release

```

Other example

```csharp

var ink = new UniInk();

// float type : GetResult_Float() answers a float , a value type with no pool and nothing to release
var res = ink.Evaluate("3333333.3333333f-3.3f+3.3f+  3.3f - 3.3f").GetResult_Float();
Console.WriteLine(res);

// double type
var res2 = ink.Evaluate("+123456789.987654321d + 987654321.123456789d").GetResult_Double();
Console.WriteLine(res2);

```

- ### ✨Support Logical Operations ( Easy extend Operator )

```csharp

var ink = new UniInk();

// bool type
var res = ink.Evaluate("1 < 2 || 2 ==1 || 2 < 1").GetResult_Bool();
Console.WriteLine(res); // true

```

## Evaluate Scripts

- ### ✨Support Variable Assignment

```csharp

var ink = new UniInk();

// the result will return the last expression
var res = ink.Evaluate("var aaa= 123 ;  var bbb =aaa + 1 ; aaa + bbb ").GetResult_Int();
Console.WriteLine(res); // 247

```

- ### ✨Support Function Call

```csharp

var ink = new UniInk();

// has API to register the function such as CRE ( RegisterFunction is an instance API )
ink.RegisterFunction("CRE", args =>
{
    // the arguments are a window on the stack : typed readers , no cast and no boxing
    // the answer is an InkValue , wrap a host object with InkValue.Obj
    return InkValue.Obj(new Card() { ID = args.Int(0), Rarity = args.Int(1) });
});

// the result will return the last expression
var res = ink.Evaluate("var a = CRE(1,3) ;   GET(a, Rarity) == 3 ").GetResult_Bool();


```

- ### ✨Support Lambda Expression

```csharp

var ink = new UniInk();

// this may be complex, but we also support it
// ( FLT / GET / Config are your own registered function and variable )
var res = ink.Evaluate("FLT(Config,var c => GET(c, Rarity) == 2 && GET(c, ID) == 1)").GetResult_Object();

```

- ### ✨Support Property Getter

```csharp

var ink = new UniInk();

// a getter answers the value the read sees : it runs once per occurrence of the name
ink.RegisterVariable("grower", new InkVariable
{
    OnRead = _ => InkValue.Int(grower++) // grower is a member variable 
});

// the result is different every time
var res = ink.Evaluate("grower + 10086").GetResult_Int();


```

- ### 🤖 Agent Skill

The package ships a skill for AI coding agents ( `skills/uniink/SKILL.md` , the
[Agent Skills](https://agentskills.io/) format ) :

- **NuGet** : it lives inside the package under `skills/uniink/` , so it is in your NuGet cache after
  `dotnet restore` ( `dotnet-inspect package Arc.UniInk -S Skills` lists it )
- **Unity** : `Window > Package Manager > UniInk > Samples > Agent Skill ( AI ) > Import` , or import it
  from the classic `.unitypackage` ( `Assets/Arc.UniInk/Skills/` )

The skill follows the [Agent Skills](https://agentskills.io/specification) layout and lives in the shared
`.agents/skills/` tree ( `.github/skills` is a symlink to it , so Copilot / VS Code find it too ) :

```
.agents/skills/uniink/
├── SKILL.md                 entry : the two rules , a decision table , the capability matrix
├── references/              syntax , types , errors , interop and tested recipes ( loaded on demand )
└── assets/UniInkSetup.cs    a copy-paste MonoBehaviour
```

`AGENTS.md` at the repository root points Codex / Cursor style clients at the same skills .

It explains the syntax that parses , the type rules , the error model , the value model of `InkValue` and how to
extend the evaluator — so an agent writes working expressions instead of guessing , and knows what the language
does **not** support . Every expression in `references/recipes.md` is checked against the
real library .

- ### ✨Support Property Setter

An assignment ( `a = 3` ) notifies the owner of the variable , so the value can be mirrored into your own field :

```csharp
var ink = new UniInk();

var health = 100;

var cell = new InkVariable
{
    OnRead  = _ => InkValue.Int(health)
  , OnWrite = value => health = value.ValueInt
};

ink.RegisterVariable("hp", cell);

ink.Evaluate("hp = hp - 10");   // the setter writes 90 back into health
```

Or register a plain cell and mirror it yourself :

```csharp
var hp = new InkVariable { Value = InkValue.Int(health), OnWrite = value => health = value.ValueInt };
ink.RegisterVariable("hp", hp);
```

- the setter runs **after** the value has been written and receives the new value
- it runs once per assignment , never when the variable is only read
- a getter runs every time the variable is **referenced** ( `hp = hp - 10` reads it for the right side ) and
  answers what that read sees , so an `if` only fires the arm that actually runs
- without a setter an assignment still works , the value just stays inside the cell

- ### ✨Support Control Flow(If Statement)


```csharp

var ink = new UniInk();

//Not Support Nested call now like : if ( xxx ) { if ( ) { }  }
var script= @" if ( 1 > 2 )      
               {                 
                  123            
               }                 
               else if ( 3 > 6 ) 
               {                 
                  456            
               }                 
               else if ( 3 < 6 ) 
               {                 
                 return 456      
               }                 
               else              
               {                 
                 return 666      
               }                 ";

// you should also copy the UniInk.Extensions.cs (Arc.UniInk/UniInk.Extensions.cs) to your project
// it provides EvaluateInt / EvaluateBool and RemoveComments , and may enlighten you to write the custom extension
var res = ink.Evaluate_IfStatement(script);
Console.WriteLine(res.ValueInt); // 456

// or simply :
// var res2 = ink.EvaluateInt(script);

```


# 📋Changelog

See [CHANGELOG.md](CHANGELOG.md) for the released versions.

# 🎮Samples

- [Arc.UniInk.Sample.Sokoban](Arc.UniInk.Sample.Sokoban/README.md) — a Sokoban window where **one UniInk
  expression per turn** controls the player . The board is exposed as variables and functions , so a human or an
  AI agent can play by writing a policy string . Includes a BFS solver that proves every level is solvable .

# 💬Support

If you have any questions, suggestions, or need assistance, please feel free
to [open an issue](https://github.com/Arc-huangjingtong/UniInk-AOT-ExpressionEvaluator/issues) on the UniInk repository.
We're here to help! 😊

Let's script with UniInk and unlock the full potential of your projects! 🚀💡🌟
