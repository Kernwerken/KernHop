using System.Diagnostics;
using KernHop.Integrations.Updates;
using Xunit;

namespace KernHop.Tests
{
    public sealed class FormerApplicationTests
    {
        #region Test Methods
        [Fact]
        public void StartsAtOnceWhenTheFormerAppIsNotRunning()
        {
            Assert.True(FormerApplication.WaitUntilClosed(() => false,
                                                          () => throw new InvalidOperationException("No question needed.")
                                                         )
                       );
        }

        [Fact]
        public void KeepsAskingUntilTheFormerAppIsClosed()
        {
            int stillRunning = 3;
            int questions = 0;
            Assert.True(FormerApplication.WaitUntilClosed(() => stillRunning-- > 0, () => ++questions > 0));
            Assert.Equal(3, questions);
        }

        [Fact]
        public void DoesNotStartBesideTheFormerAppWhenTheUserCancels()
        {
            Assert.False(FormerApplication.WaitUntilClosed(() => true, () => false));
        }

        [Fact]
        public void FindsAProgramOfThisSessionByName()
        {
            using Process current = Process.GetCurrentProcess();
            Assert.True(FormerApplication.IsRunning(current.ProcessName));
            Assert.False(FormerApplication.IsRunning("KernHop-no-such-program"));
            Assert.Equal("RustDeskHop", FormerApplication.PROCESS_NAME);
        }
        #endregion
    }
}
