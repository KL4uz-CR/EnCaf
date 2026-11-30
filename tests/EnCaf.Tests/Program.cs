using EnCaf;

var s = new Session();
var now = DateTimeOffset.UtcNow;
void Check(bool condition, string label)
{
    if (!condition) throw new Exception(label);
    Console.WriteLine("PASS: " + label);
}
Check(!s.Enabled, "Initially inactive");
s.Start(now.AddMinutes(15));
Check(s.Enabled && s.Effective(true, false), "Timed session activates");
Check(!s.Effective(true, true), "Battery pause");
Check(s.Effective(false, true), "Battery pause disabled");
Check(!s.Expire(now.AddMinutes(14)), "No early expiration");
Check(s.Expire(now.AddMinutes(15)) && !s.Enabled && s.EndsAt == null, "Expires at deadline");
s.Start(null);
Check(!s.Expire(now.AddDays(1)) && s.Enabled, "Indefinite session");
s.Stop();
Check(!s.Effective(false, false), "Manual stop");
