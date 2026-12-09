# Interop : functions , variables , threads , hosts

## Register functions

```csharp
ink.RegisterFunction("SUM", args => InkValue.Int(args.Int(0) + args.Int(1)));
```

- the delegate receives `InkArgs` : a window on the value stack , no copy and no boxing
- read it with the typed readers `Int( i )` , `Float( i )` , `Double( i )` , `Bool( i )` , `Char( i )` ,
  `Text( i )` , `Object( i )` , or `args[i]` for the raw value
- the window is only valid while the function runs : read what you need , do not keep it
- answer an `InkValue` (`InkValue.Obj(x)` for a host object) — there is no release and nothing pooled
- a function may call `ink.Evaluate(...)` again ( reentrancy is supported )

## Register variables

```csharp
ink.RegisterVariable("hp", 100);                    // built from an int by an implicit conversion
ink.RegisterVariable("hp", InkValue.Int(100));      // or from a value directly
```

The table keeps the **cell** , never its value , so assignment writes where the next read looks .

```csharp
var health = 100;

ink.RegisterVariable("hp", new InkVariable
{
    OnRead  = _ => InkValue.Int(health)
  , OnWrite = value => health = value.ValueInt
});
```

- a **getter** runs where the name is read ( `OnRead` ) and answers what that read sees , so only the arm of an
  `if` that actually runs fires it
- a **setter** runs once per assignment , after the value is written , with the new value
- `hp = hp - 10` reads once and writes once

## Threads

- each thread owns its own machine stack and frames , so one instance may be shared
- register nothing while an evaluation is running
- anything your getters , setters and `InkValue.Obj` payloads touch is your own responsibility

## Hosts

| Host | How |
|---|---|
| .NET | `dotnet add package Arc.UniInk` |
| Unity 2021.3+ | git URL `...?path=Unity/Packages/com.arc.uniink` , or the tarball / `.unitypackage` from the releases |
| copy | drop `UniInk.cs` ( required ) and `UniInk.Extensions.cs` ( optional ) into the project |

The package ships the sources , not a dll , so IL2CPP compiles and strips them like your own code.
