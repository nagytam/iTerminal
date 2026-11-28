using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Desktops;
using iConsole.Display;
using iConsole.Drivers;
using iConsole.Jobs;
using iConsole.Screens;
using iConsole.Services;
using iConsole.Test.Core;
using Moq;

namespace iConsole.Test.Desktops;

[TestClass]
[DoNotParallelize]
public class DesktopTest
{
    private static async Task WaitUntilAsync(Func<bool> condition, int timeoutMilliseconds = 1000)
    {
        var startedAt = DateTime.UtcNow;
        while (!condition())
        {
            if ((DateTime.UtcNow - startedAt).TotalMilliseconds > timeoutMilliseconds)
            {
                Assert.Fail($"Condition was not met within {timeoutMilliseconds} ms.");
            }

            await Task.Delay(25);
        }
    }

    private sealed class TestScreen : Control, IScreen
    {
        public IDesktop Desktop { get; set; } = default!;

        public int OnIdleCallCount { get; private set; }
        public Size? LastWindowSizeChanged { get; private set; }

        public TestScreen(IThemeService themeService) : base(themeService)
        {
        }

        public override void OnIdle()
        {
            OnIdleCallCount++;
        }

        public override void OnWindowSizeChanged(object? sender, Size size)
        {
            LastWindowSizeChanged = size;
            base.OnWindowSizeChanged(sender, size);
        }
    }

    private sealed class TestLabelScreen : Control, IScreen
    {
        public IDesktop Desktop { get; set; } = default!;

        public TestLabelScreen(IThemeService themeService) : base(themeService)
        {
            AddControl(new Label("VISIBLE", themeService)
            {
                ViewSize = new Size(7, 1)
            });
        }
    }

    private sealed class PriorityCaptureJob : Job
    {
        private readonly TaskCompletionSource<ThreadPriority> _capturedPriority = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public PriorityCaptureJob(JobPriority priority)
        {
            Priority = priority;
        }

        public override JobPriority Priority { get; }

        public Task<ThreadPriority> CapturedPriorityTask => _capturedPriority.Task;

        protected override Task RunAsync(CancellationToken cancellationToken)
        {
            _capturedPriority.TrySetResult(Thread.CurrentThread.Priority);
            Desktop?.CancellationTokenSource.Cancel();
            return Task.CompletedTask;
        }
    }

    [TestMethod]
    [Timeout(5000)]
    public void GetModalChildControl_ReturnsModalChild_WhenPresent()
    {
        var consoleDriver = new Mock<IConsoleDriver>(MockBehavior.Strict);
        var themeService = new Mock<IThemeService>();
        var buffer = new MockBuffer(new Size(10, 10));

        var screen = new TestScreen(themeService.Object);
        var modalChild = new Control(themeService.Object) { IsModal = true };
        screen.AddControl(modalChild);

        var desktop = new Desktop(consoleDriver.Object, screen, buffer, Enumerable.Empty<IJob>());

        var found = desktop.GetModalChildControl();

        Assert.AreSame(modalChild, found);
    }

    [TestMethod]
    [Timeout(5000)]
    public void GetModalChildControl_ReturnsTheLastModalChild_WhenSeveralAreOpen()
    {
        // A dialog opened over a dialog is a sibling attached to the root, listed after the one
        // that opened it — that is also the order they are drawn in, so the later one is the one on
        // screen and the one the keys belong to. Reading the first instead handed every key to the
        // dialog hidden underneath: Escape closed *that* and left the visible overlay stranded.
        var consoleDriver = new Mock<IConsoleDriver>(MockBehavior.Strict);
        var themeService = new Mock<IThemeService>();
        var buffer = new MockBuffer(new Size(10, 10));

        var screen = new TestScreen(themeService.Object);
        var underneath = new Control(themeService.Object) { IsModal = true };
        var onTop = new Control(themeService.Object) { IsModal = true };
        screen.AddControl(underneath);
        screen.AddControl(onTop);

        var desktop = new Desktop(consoleDriver.Object, screen, buffer, Enumerable.Empty<IJob>());

        Assert.AreSame(onTop, desktop.GetModalChildControl());
    }

    [TestMethod]
    [Timeout(5000)]
    public void GetModalChildControl_PrefersAModalNestedInsideAModal()
    {
        var consoleDriver = new Mock<IConsoleDriver>(MockBehavior.Strict);
        var themeService = new Mock<IThemeService>();
        var buffer = new MockBuffer(new Size(10, 10));

        var screen = new TestScreen(themeService.Object);
        var outer = new Control(themeService.Object) { IsModal = true };
        var inner = new Control(themeService.Object) { IsModal = true };
        outer.AddControl(inner);
        screen.AddControl(outer);

        var desktop = new Desktop(consoleDriver.Object, screen, buffer, Enumerable.Empty<IJob>());

        Assert.AreSame(inner, desktop.GetModalChildControl());
    }

    [TestMethod]
    [Timeout(5000)]
    public void GetModalChildControl_PrefersAControlThatTakesAllInput_OverAModalAddedAfterIt()
    {
        // The screen saver covers the screen and must keep the keys, even when a dialog or popup was attached after it:
        // the child list is only in draw order, and the last modal used to win, so Escape went to a control that ignored it.
        var consoleDriver = new Mock<IConsoleDriver>(MockBehavior.Strict);
        var themeService = new Mock<IThemeService>();
        var buffer = new MockBuffer(new Size(10, 10));

        var screen = new TestScreen(themeService.Object);
        var cover = new InputTakingControl(themeService.Object) { IsModal = true };
        var laterModal = new Control(themeService.Object) { IsModal = true };
        screen.AddControl(cover);
        screen.AddControl(laterModal);

        var desktop = new Desktop(consoleDriver.Object, screen, buffer, Enumerable.Empty<IJob>());

        Assert.AreSame(cover, desktop.GetModalChildControl());
    }

    private sealed class InputTakingControl(IThemeService themeService) : Control(themeService)
    {
        public override bool TakesAllInput => true;
    }

    [TestMethod]
    [Timeout(5000)]
    public void GetModalChildControl_ReturnsScreen_WhenNoModalChild()
    {
        var consoleDriver = new Mock<IConsoleDriver>(MockBehavior.Strict);
        var themeService = new Mock<IThemeService>();
        var buffer = new MockBuffer(new Size(10, 10));

        var screen = new TestScreen(themeService.Object);

        var desktop = new Desktop(consoleDriver.Object, screen, buffer, Enumerable.Empty<IJob>());

        var found = desktop.GetModalChildControl();

        Assert.AreSame(screen, found);
    }

    [TestMethod]
    [Timeout(5000)]
    public void OnIdle_SetsBufferCursorVisible_IfAnyControlWantsCursor()
    {
        var consoleDriver = new Mock<IConsoleDriver>(MockBehavior.Strict);
        var themeService = new Mock<IThemeService>();
        var buffer = new MockBuffer(new Size(10, 10));

        var screen = new TestScreen(themeService.Object);
        var child = new Control(themeService.Object)
        {
            CanFocus = true,
            IsModal = false,
            IsCursorVisible = true
        };
        screen.AddControl(child);

        _ = new Desktop(consoleDriver.Object, screen, buffer, Enumerable.Empty<IJob>());

        Assert.IsFalse(buffer.Cursor.IsCursorVisible);

        // act
        // Using the created desktop isn't required; the instance updates the shared buffer.
        screen.Desktop.OnIdle();

        Assert.IsTrue(buffer.Cursor.IsCursorVisible);
    }

    [TestMethod]
    [Timeout(5000)]
    public void StopAsync_ClosesScreens_CallsJobsAfterStop_AndClearsConsole()
    {
        var consoleDriver = new Mock<IConsoleDriver>(MockBehavior.Strict);
        consoleDriver.Setup(d => d.Clear());

        var themeService = new Mock<IThemeService>();
        var buffer = new MockBuffer(new Size(10, 10));

        var screen = new Mock<IScreen>(MockBehavior.Strict);
        screen.SetupProperty(s => s.Desktop);
        screen.Setup(s => s.Close());
        screen.SetupGet(s => s.Controls).Returns([]);

        var job = new Mock<IJob>(MockBehavior.Strict);
        job.Setup(j => j.OnInitialize(It.IsAny<IDesktop>()));
        job.Setup(j => j.OnAfterStop());

        var desktop = new Desktop(consoleDriver.Object, screen.Object, buffer, new[] { job.Object });

        desktop.StopAsync(CancellationToken.None).GetAwaiter().GetResult();

        screen.Verify(s => s.Close(), Times.Once);
        job.Verify(j => j.OnAfterStop(), Times.Once);
        consoleDriver.Verify(d => d.Clear(), Times.Once);
    }

    private sealed class DisposableLabel(IThemeService themeService) : Label("x", themeService), IDisposable
    {
        public int Disposed { get; private set; }

        public void Dispose() => Disposed++;
    }

    [TestMethod]
    [Timeout(5000)]
    public void StopAsync_DisposesTheDisposableControlsOfTheTree_SoTheirTimersStop()
    {
        var consoleDriver = new Mock<IConsoleDriver>();
        var themeService = new Mock<IThemeService>();
        var buffer = new MockBuffer(new Size(10, 10));
        var theme = new TestThemeService();
        var inner = new DisposableLabel(theme);
        var outer = new DisposableLabel(theme);
        outer.AddControl(inner);
        var screen = new Mock<IScreen>();
        screen.SetupProperty(s => s.Desktop);
        screen.SetupGet(s => s.Controls).Returns([outer]);
        var desktop = new Desktop(consoleDriver.Object, screen.Object, buffer, Array.Empty<IJob>());

        desktop.StopAsync(CancellationToken.None).GetAwaiter().GetResult();

        Assert.AreEqual(1, inner.Disposed);
        Assert.AreEqual(1, outer.Disposed);
    }

    [TestMethod]
    [Timeout(5000)]
    public void WindowSizeChangedEvent_PropagatesToFirstScreen()
    {
        var mockDriver = new Mock<IConsoleDriver>(MockBehavior.Strict);
        mockDriver.SetupGet(d => d.ForegroundColor).Returns(Color.White);
        mockDriver.SetupGet(d => d.BackgroundColor).Returns(Color.Black);

        var themeService = new Mock<IThemeService>();
        var buffer = new MockBuffer(new Size(10, 10));

        var screen = new TestScreen(themeService.Object);

        var rendererJob = new ConsoleBufferRendererJob(mockDriver.Object, buffer);

        _ = new Desktop(mockDriver.Object, screen, buffer, new IJob[] { rendererJob });

        // Raise the event from the job instance. Moq.Raise doesn't work here because this is a concrete class event.
        var windowSizeChangedField = typeof(ConsoleBufferRendererJob)
            .GetField("WindowSizeChanged", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        var handler = (EventHandler<Size>?)windowSizeChangedField?.GetValue(rendererJob);
        handler?.Invoke(rendererJob, new Size(123, 45));

        Assert.AreEqual(new Size(123, 45), screen.LastWindowSizeChanged);
    }

    [TestMethod]
    [Timeout(5000)]
    public async Task RunAsync_InitializesScreenWithConsoleWindowSize()
    {
        var consoleDriver = new Mock<IConsoleDriver>(MockBehavior.Strict);
        var initialSize = new Size(92, 24);
        consoleDriver.Setup(d => d.RefreshWindowSize());
        consoleDriver.SetupGet(d => d.WindowSize).Returns(initialSize);
        consoleDriver.Setup(d => d.Clear());
        consoleDriver.SetupGet(d => d.ForegroundColor).Returns(Color.White);
        consoleDriver.SetupGet(d => d.BackgroundColor).Returns(Color.Black);
        consoleDriver.SetupGet(d => d.IsCursorVisible).Returns(false);

        var themeService = new Mock<IThemeService>();
        var buffer = new MockBuffer(new Size(10, 10));
        var screen = new TestScreen(themeService.Object);

        var desktop = new Desktop(consoleDriver.Object, screen, buffer, Enumerable.Empty<IJob>());

        var runTask = Task.Run(desktop.RunAsync);
        await WaitUntilAsync(() => screen.LastWindowSizeChanged == initialSize && buffer.Size == initialSize, 4000);
        desktop.CancellationTokenSource.Cancel();
        await runTask;

        Assert.AreEqual(initialSize, buffer.Size);
        Assert.AreEqual(initialSize, screen.LastWindowSizeChanged);
        Assert.AreEqual(initialSize, screen.ViewSize);
        consoleDriver.Verify(d => d.RefreshWindowSize(), Times.Once);
    }

    private sealed class ResizingDuringInitScreen(IThemeService themeService, IBuffer buffer, Size resizedTo) : Control(themeService), IScreen
    {
        public IDesktop Desktop { get; set; } = default!;
        public Size? LastWindowSizeChanged { get; private set; }

        public override async Task OnInitializeAsync()
        {
            // The renderer job polls the terminal size on its own thread: a drag during start-up lands here.
            buffer.Resize(resizedTo);
            await base.OnInitializeAsync();
        }

        public override void OnWindowSizeChanged(object? sender, Size size)
        {
            LastWindowSizeChanged = size;
            base.OnWindowSizeChanged(sender, size);
        }
    }

    [TestMethod]
    [Timeout(5000)]
    public async Task RunAsync_LaysTheScreenOutForTheSizeTheBufferHasAfterInitializing()
    {
        var consoleDriver = new Mock<IConsoleDriver>(MockBehavior.Strict);
        consoleDriver.Setup(d => d.RefreshWindowSize());
        consoleDriver.SetupGet(d => d.WindowSize).Returns(new Size(80, 24));
        consoleDriver.Setup(d => d.Clear());
        consoleDriver.SetupGet(d => d.ForegroundColor).Returns(Color.White);
        consoleDriver.SetupGet(d => d.BackgroundColor).Returns(Color.Black);
        consoleDriver.SetupGet(d => d.IsCursorVisible).Returns(false);

        var resized = new Size(100, 30);
        var themeService = new Mock<IThemeService>();
        var buffer = new MockBuffer(new Size(10, 10));
        var screen = new ResizingDuringInitScreen(themeService.Object, buffer, resized);
        var desktop = new Desktop(consoleDriver.Object, screen, buffer, Enumerable.Empty<IJob>());

        var runTask = Task.Run(desktop.RunAsync);
        await WaitUntilAsync(() => screen.LastWindowSizeChanged is not null, 4000);
        desktop.CancellationTokenSource.Cancel();
        await runTask;

        Assert.AreEqual(resized, screen.LastWindowSizeChanged, "a stale 80x24 here keeps the old layout after the resize");
    }

    private sealed class StartStampJob(JobPriority priority) : Job
    {
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override JobPriority Priority => priority;

        public Task Started => _started.Task;

        protected override Task RunAsync(CancellationToken cancellationToken)
        {
            _started.TrySetResult();
            return Task.Delay(Timeout.Infinite, cancellationToken);
        }
    }

    private static Mock<IConsoleDriver> CreateRenderingDriver(Size size)
    {
        var consoleDriver = new Mock<IConsoleDriver>();
        consoleDriver.SetupGet(d => d.WindowSize).Returns(size);
        consoleDriver.SetupGet(d => d.ForegroundColor).Returns(Color.White);
        consoleDriver.SetupGet(d => d.BackgroundColor).Returns(Color.Black);
        return consoleDriver;
    }

    [TestMethod]
    [Timeout(10000)]
    public async Task RunAsync_StartsBackgroundJobsOnlyAfterTheFirstFrameHasBeenDrawn()
    {
        var size = new Size(20, 5);
        var consoleDriver = CreateRenderingDriver(size);
        var themeService = new Mock<IThemeService>();
        themeService.SetupGet(t => t.CurrentColorScheme).Returns(new ColorScheme());
        var buffer = new MockBuffer(size);
        var renderer = new ConsoleBufferRendererJob(consoleDriver.Object, buffer);
        var input = new StartStampJob(JobPriority.Input);
        var background = new StartStampJob(JobPriority.Background);

        var desktop = new Desktop(
            consoleDriver.Object, new TestLabelScreen(themeService.Object), buffer, [background, input, renderer])
        {
            BackgroundJobsGracePeriod = TimeSpan.FromSeconds(8),
        };

        var runTask = Task.Run(desktop.RunAsync);
        await input.Started.WaitAsync(TimeSpan.FromSeconds(5));
        await background.Started.WaitAsync(TimeSpan.FromSeconds(7));

        Assert.IsTrue(
            renderer.FirstFrameRendered.IsCompleted,
            "A background job must not start before the first frame is on the screen");

        desktop.CancellationTokenSource.Cancel();
        await runTask;
    }

    [TestMethod]
    [Timeout(10000)]
    public async Task RunAsync_StartsBackgroundJobsAfterTheGracePeriodWhenNoFrameIsDrawn()
    {
        var size = new Size(20, 5);
        var consoleDriver = CreateRenderingDriver(size);
        var themeService = new Mock<IThemeService>();
        var buffer = new MockBuffer(size);
        var background = new StartStampJob(JobPriority.Background);
        // A renderer that is in the job list but never completes a frame.
        var stalledRenderer = new StallingRendererJob(consoleDriver.Object, buffer);

        var desktop = new Desktop(
            consoleDriver.Object, new TestScreen(themeService.Object), buffer, [background, stalledRenderer])
        {
            BackgroundJobsGracePeriod = TimeSpan.FromMilliseconds(300),
        };

        var runTask = Task.Run(desktop.RunAsync);
        await background.Started.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsFalse(stalledRenderer.FirstFrameRendered.IsCompleted);

        desktop.CancellationTokenSource.Cancel();
        await runTask;
    }

    private sealed class StallingRendererJob(IConsoleDriver driver, IBuffer buffer) : ConsoleBufferRendererJob(driver, buffer)
    {
        protected override Task RunAsync(CancellationToken cancellationToken) => Task.Delay(Timeout.Infinite, cancellationToken);
    }

    [TestMethod]
    [Timeout(5000)]
    public async Task RunAsync_RendersInitialScreenContentIntoBufferBeforeJobsStart()
    {
        var consoleDriver = new Mock<IConsoleDriver>(MockBehavior.Strict);
        var initialSize = new Size(20, 5);
        consoleDriver.Setup(d => d.RefreshWindowSize());
        consoleDriver.SetupGet(d => d.WindowSize).Returns(initialSize);
        consoleDriver.Setup(d => d.Clear());

        var themeService = new Mock<IThemeService>();
        themeService.SetupGet(t => t.CurrentColorScheme).Returns(new ColorScheme());
        var buffer = new MockBuffer(new Size(10, 10));
        var screen = new TestLabelScreen(themeService.Object);

        var desktop = new Desktop(consoleDriver.Object, screen, buffer, Enumerable.Empty<IJob>());

        var runTask = Task.Run(desktop.RunAsync);
        await WaitUntilAsync(() => buffer.ContentAsString.Contains("VISIBLE") && buffer.MergedLayer.AsString().Contains("VISIBLE"), 4000);
        desktop.CancellationTokenSource.Cancel();
        await runTask;

        Microsoft.VisualStudio.TestTools.UnitTesting.StringAssert.Contains(buffer.ContentAsString, "VISIBLE");
        Assert.IsTrue(buffer.MergedLayer.AsString().Contains("VISIBLE"));
    }

    [TestMethod]
    [DataRow(JobPriority.Rendering, ThreadPriority.Highest)]
    [DataRow(JobPriority.Input, ThreadPriority.AboveNormal)]
    [DataRow(JobPriority.Background, ThreadPriority.BelowNormal)]
    [Timeout(5000)]
    public async Task RunAsync_StartsJobsOnThreadsWithMappedPriority(JobPriority jobPriority, ThreadPriority expectedThreadPriority)
    {
        var consoleDriver = new Mock<IConsoleDriver>(MockBehavior.Strict);
        var initialSize = new Size(20, 5);
        consoleDriver.Setup(d => d.RefreshWindowSize());
        consoleDriver.SetupGet(d => d.WindowSize).Returns(initialSize);
        consoleDriver.Setup(d => d.Clear());
        consoleDriver.SetupGet(d => d.ForegroundColor).Returns(Color.White);
        consoleDriver.SetupGet(d => d.BackgroundColor).Returns(Color.Black);
        consoleDriver.SetupGet(d => d.IsCursorVisible).Returns(false);

        var themeService = new Mock<IThemeService>();
        themeService.SetupGet(t => t.CurrentColorScheme).Returns(new ColorScheme());
        var buffer = new MockBuffer(new Size(10, 10));
        var screen = new TestScreen(themeService.Object);
        var job = new PriorityCaptureJob(jobPriority);

        var desktop = new Desktop(consoleDriver.Object, screen, buffer, new IJob[] { job });

        var runTask = Task.Run(desktop.RunAsync);
        var actualThreadPriority = await job.CapturedPriorityTask;
        await runTask;

        Assert.AreEqual(expectedThreadPriority, actualThreadPriority);
    }
}
