using Core;
var now = DateTimeOffset.UtcNow;
var failed = 0;
void Check(string name, bool ok) { Console.WriteLine($"{(ok ? "OK  " : "FEJL")} {name}"); if (!ok) failed++; }
Reading R(double liters, int min = 0, string id = "M1") => new(id, now.AddMinutes(-min), liters);
bool Valid(Reading? r) => Rules.IsValid(r, "meters/M1", now);

Check("gyldig måling", Valid(R(1)));
Check("negativt forbrug afvises", !Valid(R(-1)));
Check("NaN afvises", !Valid(R(double.NaN)));
Check("fremtidig tid afvises", !Valid(R(1, -10)));
Check("forkert topic afvises", !Valid(R(1, 0, "M2")));
Check("tom besked afvises", !Valid(null));
Check("vedvarende forbrug giver alarm", Rules.IsLeak(new[] { R(1, 2), R(1, 1), R(1) }, 3));
Check("pause giver ingen alarm", !Rules.IsLeak(new[] { R(1, 2), R(0, 1), R(1) }, 3));
Check("for få målinger giver ingen alarm", !Rules.IsLeak(new[] { R(1) }, 3));
return failed == 0 ? 0 : 1;
