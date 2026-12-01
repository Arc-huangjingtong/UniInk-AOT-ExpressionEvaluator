# Changelog

See the [project changelog](https://github.com/Arc-huangjingtong/UniInk-AOT-ExpressionEvaluator/blob/main/CHANGELOG.md).

## [2.0.0] - unreleased

- the package is one file now : `UniInk.cs` , no `UniInk.Extensions.cs`
- the evaluator compiles the expression once and runs it on a stack machine ( 16x faster on the arithmetic
  benchmark , 111x on the if statement benchmark , still 0 B per evaluation )

## [1.4.0] - 2026-11-28

- the agent skill ships as the **Agent Skill ( AI )** sample ( `Samples~/AgentSkill` )
- the Sokoban demo level is part of the repository , not of this package

## [1.3.6]

- the `if` statement path no longer leaks a pooled `InkValue` per executed branch

## [1.3.5]

- first Unity Package Manager release
- every file in the package ships a `.meta` file , so Unity no longer reports
  "no meta file , but it is in an immutable folder"

## [1.3.0]

- the library version this package was cut from
