from pathlib import Path
import xml.etree.ElementTree as E
r=Path(__file__).resolve().parents[1]
n='{http://schemas.microsoft.com/winfx/2006/xaml/presentation}'
full='CATEGORY SERVICE_LIST SERVICE_DETAIL ROOM_STAFF ROOM_DETAIL STAFF_DETAIL BOOKING_LIST BOOKING_DETAIL SELECT_SERVICE_OPTION SESSION_GROUP_LIST SESSION_GROUP_DETAIL SESSION_DETAIL MY_TASKS MY_SHIFT NOTIFICATIONS INVOICE_LIST INVOICE_DETAIL'.split()
for name in full:
 t=E.parse(r/'Components'/f'{name}.xaml').getroot(); v=t.find(n+'Viewbox'); assert v is not None and v.get('Stretch')=='Uniform', name
 assert list(v)[0].get('Width')=='704' and list(v)[0].get('Height')=='800',name
for name in ['FORM_CUSTOMER','FORM_PET']:
 s=(r/'Components'/f'{name}.cs').read_text(); assert 'FormSurface.Width = 704; FormSurface.Height = 800;' in s and 'UseCompactLayout()' in s
for p in (r/'Components').glob('*DIALOG.xaml'):
 v=E.parse(p).getroot().find(n+'Viewbox'); assert list(v)[0].get('Width')=='490' and list(v)[0].get('Height')=={'INVOICE_QR_DIALOG':'460','PAYMENT_DIALOG':'365','APPLY_DISCOUNT_DIALOG':'325'}.get(p.stem,'300'),p
for name in ['DEACTIVATE_CUSTOMER','DEACTIVATE_PET']:
 v=E.parse(r/'Components'/f'{name}.xaml').getroot().find(n+'Viewbox'); assert list(v)[0].get('Height')=='300'
for p in r.glob('Views/*/*Dashboard.xaml'):
 t=E.parse(p).getroot(); assert any('ActualHeight, ElementName=Workspace' in e.get('Height','') for e in t.iter()),p
components = {p.stem for p in (r/'Components').glob('*.xaml')}
assert set(full) <= components
assert len(components) == 46, sorted(components)
assert {'INVOICE_QR_DIALOG','DISCARD_BOOKING_DIALOG','SAVE_CUSTOMER','SAVE_PET'} <= components
print('PASS: full-page design sizes, both form modes, dialog sizes and finite workspace height')
