using System.Net;
using System.Text;
using iTerminal.Presentation.Widgets.Services.HomeAutomation;

namespace iTerminal.Presentation.Widgets.Test.Services.HomeAutomation;

[TestClass]
public class HomeAssistantClientTest
{
    private sealed class StubHandler(Func<HttpRequestMessage, (HttpStatusCode Status, string Body)> respond) : HttpMessageHandler
    {
        public List<(HttpMethod Method, Uri? Uri, string? Authorization, string Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add((request.Method, request.RequestUri, request.Headers.Authorization?.ToString(), body));
            (HttpStatusCode status, string reply) = respond(request);
            return new HttpResponseMessage(status) { Content = new StringContent(reply, Encoding.UTF8, "application/json") };
        }
    }

    private const string States = """
        [
          {"entity_id":"light.kitchen","state":"on","attributes":{"friendly_name":"Kitchen light"}},
          {"entity_id":"lock.front_door","state":"locked","attributes":{}},
          {"entity_id":"sensor.no_name","state":"21.5","attributes":{"unit_of_measurement":"°C"}},
          {"state":"on"},
          {"entity_id":"broken","state":"on"}
        ]
        """;

    [Timeout(60_000)]
    [TestMethod]
    public void ParseStates_ReadsIdNameAndStateAndSkipsEntriesWithoutADomain()
    {
        var entities = HomeAssistantClient.ParseStates(States);

        Assert.AreEqual(3, entities.Count);
        Assert.AreEqual("Kitchen light", entities[0].Name);
        Assert.AreEqual("light", entities[0].Domain);
        Assert.IsTrue(entities[0].IsOn);
        Assert.AreEqual("lock.front_door", entities[1].Name, "no friendly name: the id is the name");
        Assert.AreEqual("sensor.no_name", entities[2].Name);
        Assert.AreEqual("21.5", entities[2].State);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void OnlyLightsSwitchesInputBooleansAndFansCanBeSwitched()
    {
        var entities = HomeAssistantClient.ParseStates(States);

        Assert.IsTrue(entities[0].CanSwitch);
        Assert.IsFalse(entities[1].CanSwitch, "a lock is not switched");
        Assert.IsFalse(entities[2].CanSwitch, "a sensor is not switched");
        Assert.IsFalse(new HomeEntity("lock.front_door", "Front door", "locked").CanSwitch, "a lock is never switched here");
    }

    [Timeout(60_000)]
    [DataTestMethod]
    [DataRow("https://home.example:8123", true)]
    [DataRow("http://localhost:8123", true)]
    [DataRow("http://127.0.0.1:8123/", true)]
    [DataRow("http://home.example:8123", false)]
    [DataRow("https://user:secret@home.example", false)]
    [DataRow("ftp://home.example", false)]
    [DataRow("not a url", false)]
    [DataRow("", false)]
    public void ParseAddress_AcceptsHttpsAndThisMachineOnly(string text, bool accepted)
    {
        Assert.AreEqual(accepted, HomeAssistantClient.ParseAddress(text) is not null, text);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task StatesAreReadWithTheTokenInTheHeaderOnly()
    {
        var handler = new StubHandler(_ => (HttpStatusCode.OK, States));
        var client = new HomeAssistantClient(new HttpClient(handler), new Uri("https://home.example:8123"), "token-1");

        var entities = await client.StatesAsync();

        Assert.AreEqual(3, entities.Count);
        Assert.AreEqual("https://home.example:8123/api/states", handler.Requests[0].Uri!.ToString());
        Assert.AreEqual("Bearer token-1", handler.Requests[0].Authorization);
        Assert.IsFalse(handler.Requests[0].Uri!.ToString().Contains("token", StringComparison.Ordinal));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ASwitchPostsTheToggleServiceForTheEntity()
    {
        var handler = new StubHandler(_ => (HttpStatusCode.OK, "[]"));
        var client = new HomeAssistantClient(new HttpClient(handler), new Uri("https://home.example:8123/ha"), "token-1");

        await client.ToggleAsync(new HomeEntity("light.kitchen", "Kitchen light", "on"));

        Assert.AreEqual(HttpMethod.Post, handler.Requests[0].Method);
        Assert.AreEqual("https://home.example:8123/ha/api/services/homeassistant/toggle", handler.Requests[0].Uri!.ToString());
        Assert.AreEqual("{\"entity_id\":\"light.kitchen\"}", handler.Requests[0].Body);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ASwitchOfAnEntityThatCannotBeSwitchedIsRefusedBeforeAnyRequest()
    {
        var handler = new StubHandler(_ => (HttpStatusCode.OK, "[]"));
        var client = new HomeAssistantClient(new HttpClient(handler), new Uri("https://home.example:8123"), "token-1");

        try
        {
            await client.ToggleAsync(new HomeEntity("lock.front_door", "Front door", "locked"));
            Assert.Fail("a lock must not be switched");
        }
        catch (InvalidOperationException)
        {
        }
        Assert.AreEqual(0, handler.Requests.Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFailedReadThrowsSoTheDialogCanSayWhy()
    {
        var handler = new StubHandler(_ => (HttpStatusCode.Unauthorized, "{}"));
        var client = new HomeAssistantClient(new HttpClient(handler), new Uri("https://home.example:8123"), "wrong");

        try
        {
            await client.StatesAsync();
            Assert.Fail("an unauthorized read must fail");
        }
        catch (HttpRequestException)
        {
        }
    }
}
