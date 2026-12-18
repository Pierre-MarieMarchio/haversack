#!/usr/bin/env dotnet
#:property PublishAot=false
#:include pm/**/*.cs
using Haversack.Tools.Pm;

return Cli.Run(args, Context.ForToolsFolder((string)AppContext.GetData("EntryPointFileDirectoryPath")!));
