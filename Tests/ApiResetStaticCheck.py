from pathlib import Path
import xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
a=(r/'Services/PetSpaApi.cs').read_text()
assert 'HttpClient' in a and 'AuthenticationHeaderValue("Bearer", Session.AccessToken)' in a
assert 'api/auth/login' in a and 'api/auth/logout' in a
assert 'expectedRole' in a and 'checked((int)c.Id)' in a
for p in r.rglob('*.xaml'): ET.parse(p)
print('PASS: API foundation static check (replaces obsolete offline-only API reset check)')
