from pathlib import Path
import xml.etree.ElementTree as ET
import re
r=Path(__file__).resolve().parents[1]; b=r/'Components'; ns='{http://schemas.microsoft.com/winfx/2006/xaml}'
for p in b.glob('*.xaml'):
    assert p.stem==p.stem.upper() and not p.stem.endswith('VIEW')
    tree=ET.parse(p); cs='\n'.join(x.read_text() for x in b.glob(p.stem+'*.cs'))
    assert tree.getroot().get(ns+'Class').endswith('.'+p.stem)
    assert re.search(r'partial class '+p.stem+r'\b',cs)
    for n in tree.iter():
        for key in ('Click','MouseLeftButtonUp','Loaded','SelectionChanged','TextChanged'):
            if key in n.attrib: assert re.search(r'\b'+n.attrib[key]+r'\s*\(',cs),(p.name,key,n.attrib[key])
for name in ('FORM_PET','FORM_CUSTOMER'):
    cs=(b/(name+'.cs')).read_text()
    assert 'SaveButton.Visibility = view ? Visibility.Collapsed' in cs
    assert 'UploadPhotoArea.IsHitTestVisible = !view' in cs
    assert re.search(r'public bool RequestSave\(\)\s*\{\s*if \(Mode == "VIEW"\) return false;', cs)
c=(r/'Views/Customer/CustomerDashboard.xaml.cs').read_text()
assert 'AddPet.LoadPet(customer.Id, selectedPet, true)' in c and 'AddPetRequested +=' not in c
print('PASS: component names/classes, event handlers, read-only guards and customer routing')
