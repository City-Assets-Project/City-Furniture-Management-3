// Run after compiling the two dependency-free TS files with tsc (see PERSON3_HANDOFF.md).
const assert = require('node:assert/strict');
const path = require('node:path');
const rules = require(path.resolve(process.argv[2] || './person3-rule-build/maintenance-rules.js'));
let n=0;
const equal=(a,b)=>{assert.deepEqual(a,b);n++};
equal(rules.parseAssetCode(' ben-000123 '),'BEN-000123');
equal(rules.parseAssetCode('https://example.org/assets/scan/STL-000004?x=1'),'STL-000004');
equal(rules.parseAssetCode('http://localhost:4200/assets/scan/BEN-000001/'),'BEN-000001');
equal(rules.parseAssetCode('https://example.org/login'),null);
equal(rules.parseAssetCode('javascript:alert(1)'),null);
equal(rules.parseAssetCode('https://example.org/assets/scan/%2Fadmin'),null);
equal(rules.parseAssetCode('BEN-12'),null);
equal(rules.parseAssetCode(''),null);
for (const bad of [null,'','//external.example','/\\external.example','https://external.example','javascript:alert(1)','/login','/login?returnUrl=/login']) equal(rules.safeReturnUrl(bad),'/dashboard');
equal(rules.safeReturnUrl('/users-list'),'/users-list');
equal(rules.safeReturnUrl('/new-inspection?assetId=1'),'/new-inspection?assetId=1');
equal(rules.safeReturnUrl('/work-orders/99'),'/work-orders/99');
const roles=['Admin','Inspector','Technician'];
const statuses=['Open','Assigned','InProgress','Completed','Verified','Cancelled'];
for (const role of roles) for(const status of statuses) for (const owns of [true,false]) {
  let expected=[];
  if(role==='Admin'&&status==='Open')expected=['assign','cancel'];
  if(role==='Admin'&&status==='Assigned')expected=['cancel'];
  if(role==='Technician'&&owns&&status==='Assigned')expected=['start'];
  if(role==='Technician'&&owns&&status==='InProgress')expected=['complete'];
  if((role==='Admin'||role==='Inspector')&&status==='Completed')expected=['verify','reopen'];
  equal(rules.availableActions(role,status,owns),expected);
}
assert.match(rules.localDateTime(),/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/);n++;
console.log(`PASS: ${n} frontend rule assertions (QR parsing, local redirects, role/status action matrix, local date).`);
