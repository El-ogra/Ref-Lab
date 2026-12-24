using System.Windows;
using System.Windows.Controls;
using RefLab.Presentation.Common;

namespace RefLab.Presentation.Tests.ViewModels;

/// <summary>
/// The direction of the layout.
/// </summary>
/// <remarks>
/// <para>
/// The service is the rule that binds the layout to the language: Arabic is
/// laid out right to left, English left to right, and the change reaches the
/// root of the application at once, without a restart.
/// </para>
/// <para>
/// The tests below run on the laboratory's own machine: they need the WPF
/// types, which the build agent does not have.
/// </para>
/// </remarks>
public sealed class LayoutDirectionServiceTests
{
    [Fact]
    public void Arabic_is_laid_out_right_to_left()
    {
        var service = new LayoutDirectionService();

        Assert.Equal(FlowDirection.RightToLeft, service.DirectionOf(UiLanguage.Arabic));
    }

    [Fact]
    public void English_is_laid_out_left_to_right()
    {
        var service = new LayoutDirectionService();

        Assert.Equal(FlowDirection.LeftToRight, service.DirectionOf(UiLanguage.English));
    }

    [Fact]
    public void The_root_carries_the_direction_of_the_language()
    {
        // WPF elements can only be created on a single-threaded apartment.
        Exception? failure = null;

        var thread = new Thread(() =>
        {
            try
            {
                var service = new LayoutDirectionService();
                var root = new Grid();

                service.Apply(root, UiLanguage.Arabic);

                Assert.Equal(FlowDirection.RightToLeft, root.FlowDirection);

                service.Apply(root, UiLanguage.English);

                Assert.Equal(FlowDirection.LeftToRight, root.FlowDirection);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);

        // A test that hangs must not hang the suite: the thread is given a
        // bounded time to finish, and a thread that did not is reported as a
        // failure rather than as an absent result.
        thread.IsBackground = true;
        thread.Start();

        if (!thread.Join(TimeSpan.FromSeconds(30)))
        {
            throw new TimeoutException(
                "The single-threaded apartment did not finish within thirty seconds.");
        }

        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }
}
