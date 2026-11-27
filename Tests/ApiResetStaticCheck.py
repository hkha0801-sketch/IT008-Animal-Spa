from pathlib import Path
import re
import xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]
assert not (root/'Services/ApiClient.cs').exists()
assert not (root/'openapi.yaml').exists()
pattern=re.compile(r'\b(?:HttpClient|HttpRequestMessage|HttpWebRequest|WebClient|ApiClient|CheckHealthAsync|CheckConnectionAsync|RetryConnectionButton|ConnectionStatus|LoginViews_Loaded)\b|https?://localhost|/api/',re.I)
for p in root.rglob('*'):
    if p.suffix in ('.cs','.xaml','.csproj','.json','.config','.yaml'):
        assert not pattern.search(p.read_text(encoding='utf-8-sig')), str(p)
for p in root.rglob('*.xaml'): ET.parse(p)
assert 'Offline demo' in (root/'Views/LoginViews.xaml').read_text()
assert 'LoginButton_Click' in (root/'Views/LoginViews.xaml.cs').read_text()
assert (root/'Services/BookingWorkflowStore.cs').exists()
print('API reset static check PASS')
