using System.Runtime.CompilerServices;

// The EditMode tests build a ClaudeProvider on a scripted HttpMessageHandler, so they run with no
// key and no network (DR-034). Only they are given access.
[assembly: InternalsVisibleTo("Agenerela.Tests.Editor")]
