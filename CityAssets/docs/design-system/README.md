<div dir="rtl">

# دليل تصميم CityAssets

هذا هو المرجع المعتمد لشكل الواجهة. أي صفحة جديدة أو معدّلة لازم تطابقه، وأي PR بيخالفه بيرجع لصاحبه.

كل شاشة بتجاوب على سؤال واحد: شو لازم يصير هلأ لهالأصل؟ لون واحد للفعل، وكبسة أساسية وحدة، وحالة بتنفهم من نظرة.

## المحتويات

1. [شكل التصميم](#شكل-التصميم)
2. [كيف تستخدمه](#كيف-تستخدمه)
3. [خمس قواعد ما بتنكسر](#خمس-قواعد-ما-بتنكسر)
4. [الألوان](#الألوان)
5. [الخط](#الخط)
6. [المكونات](#المكونات)
7. [كبسات كل صفحة](#كبسات-كل-صفحة)
8. [قائمة فحص قبل كل PR](#قائمة-فحص-قبل-كل-pr)
9. [التعديلات المطلوبة على الكود الحالي](#التعديلات-المطلوبة-على-الكود-الحالي)

## شكل التصميم

الصور تصوّر للشكل النهائي، والأسماء والأرقام فيها للمثال فقط. نفس الشاشات موجودة HTML بمجلد [`mockups`](mockups): نزّل الريبو وافتحها بالمتصفح، وافحص أي عنصر بـ DevTools.

### لوحة التحكم

</div>

![Operations dashboard mockup](images/dashboard.png)

<div dir="rtl">

### قائمة أوامر العمل

</div>

![Work orders list mockup](images/work-orders.png)

<div dir="rtl">

### تفاصيل أمر العمل

</div>

![Work order details mockup](images/work-order-details.png)

<div dir="rtl">

### الموبايل للفني والمفتش

</div>

![Mobile mockups: my work orders, new inspection, complete repair](images/mobile.png)

<div dir="rtl">

## كيف تستخدمه

| الملف | شو فيه |
| --- | --- |
| [`tokens.css`](tokens.css) | كل الألوان والمسافات والزوايا كمتغيرات |
| [`components.css`](components.css) | شكل الكبسات والشارات والجداول والنماذج والرسائل |
| [`mockups`](mockups) | الشاشات التصورية HTML |
| [`images`](images) | صور الشاشات والألوان والمكونات |

### التركيب مرة وحدة ومن شخص واحد

1. انسخ `tokens.css` و `components.css` إلى `frontend/src/styles/`.
2. عدّل `styles` داخل `frontend/angular.json` بالترتيب الموجود بالكود تحت هالقائمة.
3. احذف من `styles.css` كل قاعدة موجودة بـ `components.css`، وخلّي فقط تخطيط الصفحة: `.shell` و `.topbar` و `.main` و `.dashboard-grid` وقواعد الطباعة وقواعد القائمة على الموبايل.
4. احذف من `maintenance.css` قواعد `button` و `.primary` و `.danger` و `input` و `.status` و `.priority` و `table` و `.notice`. هاد الملف محمّل داخل المكونات، فإذا ضلّت القواعد فيه بتغلب الدليل.
5. ضيف كلاس `primary` لكبسات الحفظ والإنشاء، لأن الكبسة بدون كلاس صارت ثانوية.

</div>

```json
"styles": [
  "src/styles/tokens.css",
  "node_modules/leaflet/dist/leaflet.css",
  "node_modules/leaflet.markercluster/dist/MarkerCluster.css",
  "node_modules/leaflet.markercluster/dist/MarkerCluster.Default.css",
  "src/styles/components.css",
  "src/styles.css"
]
```

<div dir="rtl">

### شغلك اليومي

1. اسحب آخر نسخة من `main` قبل ما تبدأ.
2. دوّر على صفحتك بجدول [كبسات كل صفحة](#كبسات-كل-صفحة).
3. انسخ كود المكوّن من هون، ولا تكتب شكل جديد.
4. امشِ على [قائمة الفحص](#قائمة-فحص-قبل-كل-pr) قبل ما تفتح الـ PR.

محتاج لون أو مكوّن مش موجود؟ اسأل الفريق أول، وبينضاف للدليل قبل الكود.

</div>

<div dir="rtl">

## خمس قواعد ما بتنكسر

1. كبسة `primary` وحدة بكل شاشة. إذا طلعوا ثنتين، وحدة منهم لازم تصير ثانوية.
2. ممنوع كتابة لون hex داخل أي مكوّن أو ملف TypeScript. استخدم المتغير، مثل `var(--brand)`.
3. اللون لحاله ما بيحكي معنى. الحالة معها دائرة ونص، والأولوية معها أعمدة ونص.
4. كل إجراء ما بيرجع لازم يمر على `ConfirmDialog`.
5. نفس الفعل بنفس الاسم من الكبسة للرسالة: Create work order ثم Work order #118 created.

</div>

<div dir="rtl">

## الألوان

| الدور | المتغير | القيمة | وين |
| --- | --- | --- | --- |
| الفعل | `brand` | #0b6252 | الكبسة الأساسية والروابط |
| القائمة | `asphalt` | #112c33 | القائمة الجانبية فقط |
| الانتباه | `signal` | #f5b81c | الصفحة النشطة والعدّاد داخل القائمة فقط |
| الخطر | `danger` | #b42318 | الإلغاء والحذف والخطأ والتأخير |
| الخلفية | `ground` | #f2f5f6 | خلفية الصفحة |
| السطح | `surface` | #ffffff | اللوحات والجداول والحقول |
| النص | `ink` | #14262b | النص الأساسي |
| نص ثانوي | `ink-muted` | #4a6066 | الوصف والتواريخ |

- الأخضر `brand` معناه فعل. لا تلوّن فيه عناوين أو أيقونات زينة.
- الأحمر `danger` معناه خطر أو خطأ. لا تستخدمه للفت الانتباه.
- الأصفر `signal` ما بيطلع برّا القائمة الجانبية. التنبيه داخل الصفحة لونه `status-progress-soft`.
- كل حدود الحقول والكبسات `line-strong`. اللون `line` للفواصل فقط لأنه فاتح.
- النظام فاتح فقط. الفني بيشتغل برّا تحت الشمس، فلا تضيف dark mode.

</div>

![All color tokens with their hex values](images/colors.png)

<div dir="rtl">

### كل المتغيرات

| المتغير | القيمة | وين بينستخدم |
| --- | --- | --- |
| `ground` | `#f2f5f6` | خلفية كل الصفحات. |
| `surface` | `#ffffff` | اللوحات والجداول والحقول والنوافذ. |
| `surface-sunken` | `#e8eeee` | رأس الجدول والكبسة المعطّلة. لا تستخدمه كخلفية صفحة. |
| `ink` | `#14262b` | النص الأساسي على ground و surface و surface-sunken، والنص فوق signal. |
| `ink-muted` | `#4a6066` | النص الثانوي والتواريخ والوصف على ground و surface و surface-sunken. |
| `line` | `#d5e0e0` | فواصل الجداول وحدود اللوحات. للزينة فقط، مش حدود حقول. |
| `line-strong` | `#75898d` | حدود الحقول والكبسات الثانوية على surface و ground (3:1 أو أكثر). |
| `brand` | `#0b6252` | الكبسة الأساسية والروابط والعنصر المختار. نص أبيض فوقه، أو نص على surface و ground و brand-soft. |
| `brand-hover` | `#084b3f` | الكبسة الأساسية عند hover. |
| `brand-press` | `#063a31` | الكبسة الأساسية لحظة الضغط. |
| `on-brand` | `#ffffff` | النص والأيقونات فوق brand و brand-hover و brand-press و danger. |
| `brand-soft` | `#e1f1ec` | خلفية hover للكبسة الثانوية والصف المختار بالجدول. |
| `mint` | `#a7dfbd` | خلفية شعار CityAssets والأيقونات فوق asphalt. ممنوع كنص على الأبيض. |
| `asphalt` | `#112c33` | القائمة الجانبية فقط. |
| `asphalt-raised` | `#24514f` | عنصر القائمة عند hover أو لما يكون نشط. |
| `on-asphalt` | `#e7f0ee` | نص القائمة الجانبية فوق asphalt و asphalt-raised. |
| `signal` | `#f5b81c` | أصفر إشارات الطرق: علامة الصفحة النشطة وعدّاد الإشعارات وحلقة التركيز داخل القائمة. النص فوقه ink. |
| `focus` | `#1d5fd0` | حلقة التركيز بالكيبورد على ground و surface. داخل القائمة استخدم signal. |
| `danger` | `#b42318` | الكبسة الخطرة ونص الخطأ وحدود الحقل الغلط على surface و danger-soft. |
| `danger-hover` | `#8f1a11` | الكبسة الخطرة المعبّاة عند hover. |
| `danger-soft` | `#fdebe8` | خلفية رسالة الخطأ وشارة Overdue وhover الكبسة الخطرة. |
| `success-ink` | `#14573f` | نص رسالة النجاح وشارات Active و Converted فوق success-soft. |
| `success-soft` | `#dcf1e6` | خلفية رسالة النجاح وشارات Active و Converted. |
| `status-open-ink` | `#1d4f91` | نص Open و New، ونص رسالة المعلومات، فوق status-open-soft. |
| `status-open-soft` | `#e3edfa` | خلفية Open و New ورسالة المعلومات. |
| `status-assigned-ink` | `#54409b` | نص Assigned فوق status-assigned-soft. |
| `status-assigned-soft` | `#ece8f8` | خلفية Assigned. |
| `status-progress-ink` | `#744700` | نص InProgress و UnderMaintenance ورسالة التنبيه فوق status-progress-soft. |
| `status-progress-soft` | `#fdefcc` | خلفية InProgress و UnderMaintenance ورسالة التنبيه. |
| `status-completed-ink` | `#0b565c` | نص Completed فوق status-completed-soft. |
| `status-completed-soft` | `#d5eeee` | خلفية Completed، يعني الشغل خلص وبستنى التحقق. |
| `status-verified` | `#0b6252` | خلفية Verified المعبّاة، والنص on-brand. الحالة الوحيدة المعبّاة لأنها النهاية الناجحة. |
| `status-closed-ink` | `#47575c` | نص Cancelled و Removed و Dismissed فوق status-closed-soft. |
| `status-closed-soft` | `#e6ebec` | خلفية Cancelled و Removed و Dismissed. |
| `priority-low` | `#3a7496` | أعمدة ودبوس الأولوية Low على surface. |
| `priority-medium` | `#946700` | أعمدة ودبوس الأولوية Medium على surface. |
| `priority-high` | `#b8470a` | أعمدة ودبوس الأولوية High على surface. |
| `priority-urgent` | `#9c1a12` | أعمدة ودبوس الأولوية Urgent على surface. |

</div>

<div dir="rtl">

## الخط

الخط Overpass، وأصله من خط لوحات الطرق، فمناسب لنظام بلدية. وللعربي IBM Plex Sans Arabic.

- الأوزان ثلاثة: 400 للنص، و600 للكبسات والعناوين الصغيرة، و700 لعناوين الصفحات والأرقام.
- أصغر حجم 13px. الحقول 16px.
- الكتابة Sentence case: Create work order. ممنوع Create Work Order وممنوع كل الأحرف كبيرة.
- الأرقام بالجداول `font-variant-numeric: tabular-nums` عشان الخانات تصطف.

| النمط | الحجم والسطر | الوزن | وين |
| --- | --- | --- | --- |
| `page-title` | 32px و 38px | 700 | عنوان الصفحة h1، مرة وحدة بالصفحة. |
| `section-title` | 20px و 28px | 700 | عنوان اللوحة h2. |
| `metric` | 36px و 40px | 700 | رقم لوحة المؤشرات. |
| `body` | 16px و 24px | 400 | النص العادي والحقول. |
| `control` | 15px و 20px | 600 | نص الكبسات وعناوين الحقول. |
| `table` | 15px و 22px | 400 | خلايا الجداول. |
| `small` | 13px و 18px | 400 | التواريخ والنص المساعد. أصغر حجم مسموح. |
| `badge` | 13px و 18px | 600 | شارات الحالة والأولوية. |

</div>

<div dir="rtl">

## المسافات والزوايا

- المسافات من السلّم فقط: 4، 8، 12، 16، 24، 32، 48.
- بين كبستين `space-2`، وبين حقلين `space-4`، وبين لوحتين `space-5`.
- الزوايا: `radius-md` للكبسات والحقول، و`radius-lg` للوحات، و`radius-pill` لشارات الحالة فقط. كبسة بيضاوية ممنوعة لأنها بتشبه الشارة.
- الظل `shadow-overlay` للنوافذ والقوائم المنبثقة فقط.

| المتغير | القيمة | وين |
| --- | --- | --- |
| `space-1` | 4px | بين الأيقونة والنص داخل الشارة. |
| `space-2` | 8px | بين الأيقونة والنص بالكبسة، وبين كبستين جنب بعض. |
| `space-3` | 12px | حشوة خلية الجدول وبين الحقل ورسالته. |
| `space-4` | 16px | بين حقول النموذج وحشوة اللوحة على الموبايل. |
| `space-5` | 24px | حشوة اللوحة على الديسكتوب وبين اللوحات. |
| `space-6` | 32px | بين رأس الصفحة والمحتوى. |
| `space-7` | 48px | هامش الصفحة على الديسكتوب. |
| `control-sm` | 32px | ارتفاع كبسة داخل صف جدول، ديسكتوب فقط. |
| `control-md` | 40px | ارتفاع الكبسة والحقل العادي. |
| `control-lg` | 48px | ارتفاع كبسات الفني والمفتش بالميدان وكل الكبسات على الموبايل. |
| `radius-sm` | 4px | أعمدة الأولوية وخانات الاختيار. |
| `radius-md` | 8px | الكبسات والحقول والرسائل. |
| `radius-lg` | 12px | اللوحات والجداول والنوافذ والصور. |
| `radius-pill` | 999px | شارات الحالة وعدّاد الإشعارات فقط. |

</div>

<div dir="rtl">

## المكونات

</div>

![Buttons, status badges, priorities, forms, messages and the confirm dialog](images/components.png)

<div dir="rtl">

### الكبسات

خمسة أشكال فقط، وكبسة `primary` وحدة بكل شاشة.

| الشكل | الكلاس | متى |
| --- | --- | --- |
| أساسية | `primary` | الخطوة اللي الصفحة موجودة عشانها: حفظ، إنشاء، بدء، تحقق. |
| ثانوية | بدون كلاس | أي إجراء مساعد: Export CSV، Reset، Back، Refresh. |
| هادئة | `quiet` | إجراء خفيف ومتكرر: Mark read، Cancel داخل نافذة. |
| خطرة | `danger` | تفتح نافذة تأكيد: Cancel order، Retire asset. |
| خطرة معبّاة | `danger solid` | داخل نافذة التأكيد فقط. |

- الأحجام: `control-md` هو العادي، و `large` لشاشات الفني والمفتش، و `small` داخل صف الجدول.
- أثناء الإرسال حط `aria-busy="true"` وغيّر النص: Save صارت Saving…، وامنع الضغطة الثانية بالكود.
- الكبسة المعطّلة لازم يكون جنبها سبب مكتوب، مثل Add an after photo to continue.
- النص فعل + اسم: Create work order. ممنوع Submit و OK و Yes لحالها.
- كبسة بتنقل لصفحة ثانية هي `<a class="button">`، وكبسة بتنفّذ إجراء هي `<button type="button">`.

</div>

```html
<button type="submit" class="primary" [disabled]="form.invalid || busy" [attr.aria-busy]="busy">
  {{ busy ? 'Saving…' : 'Create work order' }}
</button>
<button type="button">Export CSV</button>
<button type="button" class="quiet">Mark read</button>
<button type="button" class="danger" (click)="confirmCancel.showModal()">Cancel order</button>
<button type="button" class="primary large">Start repair</button>
<a class="button primary" routerLink="/create-asset"><span class="icon" aria-hidden="true">add</span>Register asset</a>
```

<div dir="rtl">

### كبسات أمر العمل حسب الحالة

الكبسات اللي بتظهر حسب حالة أمر العمل ودور المستخدم، ومأخوذة من `availableActions()` بملف `maintenance-rules.ts`.

| الحالة | الدور | الأساسية | الثانية |
| --- | --- | --- | --- |
| Open | Admin | Assign | Cancel order (`danger`) |
| Assigned | Admin | ما في | Cancel order (`danger`) |
| Assigned | Technician صاحب الأمر | Start repair (`large`) | ما في |
| InProgress | Technician صاحب الأمر | Complete repair (`large`) | ما في |
| Completed | Admin أو Inspector | Verify repair | Reopen order |
| Verified و Cancelled | الكل | ما في | ما في |

- الإجراء الممنوع على الدور ما بيظهر أبداً. ما نعرضه معطّل.
- الإجراء المسموح بس ناقصه بيانات بيظهر معطّل مع السبب.
- الكلمة repair ثابتة بكل مكان: Start repair و Complete repair و Verify repair.

</div>

<div dir="rtl">

### شارة الحالة

شارة الحالة، والدائرة فيها بتتعبّى كل ما الشغل تقدّم.

- Open فاضية، Assigned ربع، InProgress نص، Completed ثلاث أرباع، Verified كاملة، والملغي عليه خط. هيك بتنفهم بدون لون.
- الكود: `<span class="status" [attr.data-status]="w.status">`. قيمة `data-status` هي اسم الـ enum بالباك إند حرفياً.
- النص المعروض مفصول: InProgress بتنعرض In progress، و UnderMaintenance بتنعرض Under maintenance.
- Overdue مش حالة. هي علامة إضافية جنب الحالة: `status overdue`.
- الشارة مش كبسة. لا hover ولا cursor.

</div>

```html
<!-- statusLabel() turns InProgress into "In progress" -->
<span class="status" [attr.data-status]="w.status">{{ statusLabel(w.status) }}</span>
<span class="status overdue" *ngIf="w.isOverdue">Overdue</span>
```

<div dir="rtl">

### الأولوية

أولوية أمر العمل بأعمدة من 1 إلى 4.

- الكود: `<span class="priority" [attr.data-priority]="w.priority">`.
- عدد الأعمدة هو المعنى واللون بيساعد. لا تعرض اللون لحاله.
- نفس ألوان `priority-low` إلى `priority-urgent` مستخدمة بدبابيس الخريطة.
- بدون خلفية، عشان ما تنخلط مع شارة الحالة بنفس الصف.

</div>

```html
<span class="priority" [attr.data-priority]="w.priority">{{ w.priority }}</span>
```

<div dir="rtl">

### تقييم حالة الأصل

تقييم حالة الأصل من 1 إلى 5 بعد الفحص.

- الكود: `<span class="condition" [attr.data-rating]="i.conditionRating">2 of 5</span>`.
- الرقم لازم يكون مكتوب دايماً.
- تقييم 1 أو 2 بيطلب صورة. اعرض هالشرط جنب الحقل قبل ما المفتش يكبس حفظ.
- أصل بدون فحص: اكتب Not inspected، ولا تعرض صفر.

</div>

```html
<span class="condition" [attr.data-rating]="i.conditionRating">{{ i.conditionRating }} of 5</span>
```

<div dir="rtl">

### الحقول والنماذج

حقل بعنوان فوقه ورسالة تحته.

- العنوان دايماً ظاهر فوق الحقل. الـ placeholder مثال وليس عنوان.
- حجم خط الحقل 16px، لأن أقل من هيك الآيفون بيعمل zoom.
- الخطأ بيظهر تحت الحقل نفسه بعد ما المستخدم يطلع منه، مع `aria-invalid="true"` و `aria-describedby`.
- رسالة الخطأ بتحكي شو يعمل: Enter a cost of 0 or more. ممنوع Invalid input.
- النموذج عمود واحد بعرض 640px، وكبسة الحفظ بآخره على جهة البداية.
- الوحدة بالعنوان: Actual cost (JOD).

</div>

```html
<form class="form" [formGroup]="completeForm" (ngSubmit)="complete()">
  <label>Actual cost (JOD)
    <input type="number" min="0" step="0.01" formControlName="actualCost"
      [attr.aria-invalid]="showCostError || null" aria-describedby="cost-error">
    <span class="field-error" id="cost-error" *ngIf="showCostError">Enter a cost of 0 or more.</span>
  </label>
  <button type="submit" class="primary">Complete repair</button>
</form>
```

<div dir="rtl">

### رأس الصفحة

رأس كل صفحة: عنوان، سطر وصف، والكبسات على الجهة الثانية.

- `h1` واحد بالصفحة وبنفس اسم الرابط بالقائمة.
- بالأكثر كبسة أساسية وكبستين ثانويات.
- لا تكتب أرقام المتطلبات مثل FR-19 ولا وسوم مثل MAINTENANCE فوق العنوان. هاي للفريق مش للمستخدم.
- على الموبايل الكبسات بتنزل تحت العنوان بعرض كامل.

</div>

```html
<header class="page-header">
  <div><h1>Asset inventory</h1><p>Find and manage municipal infrastructure.</p></div>
  <div class="actions">
    <a class="button primary" routerLink="/create-asset">Register asset</a>
  </div>
</header>
```

<div dir="rtl">

### اللوحة وصفوف السجلات

لوحة بيضا بتجمع محتوى واحد، وبداخلها صفوف سجلات.

- حدود `line` بدون ظل. الظل للنوافذ فقط.
- لا تحط لوحة جوّا لوحة. افصل بعنوان ومسافة `space-5`.
- الصف: الاسم والتفاصيل على جهة، والحالة على الجهة الثانية.

</div>

```html
<section class="panel">
  <div class="section-heading"><h2>Recent work orders</h2><a routerLink="/work-orders-list">All work orders</a></div>
  <div class="record-row">
    <span><strong>Repair broken backrest slats</strong><small>BEN-000102, due 28 Dec 2026</small></span>
    <span class="status" data-status="Assigned">Assigned</span>
  </div>
</section>
```

<div dir="rtl">

### شريط الأرقام

شريط أرقام لوحة التحكم. الأرقام بالمثال للعرض فقط.

- كل رقم رابط بيفتح القائمة مفلترة عليه.
- `alert` فقط لما الرقم أكبر من صفر وبحتاج تدخّل، مثل Overdue.
- لا تعرض سهم أو رمز مكان الرقم. إذا الرقم مش جاهز لا تحط الخانة.
- من 3 إلى 5 أرقام.

</div>

```html
<div class="metrics">
  <a routerLink="/assets-list">Total assets<strong>{{ totalAssets | number }}</strong></a>
  <a routerLink="/work-orders-list" [class.alert]="overdue > 0">Overdue<strong>{{ overdue }}</strong></a>
</div>
```

<div dir="rtl">

### الجدول

جدول القوائم مع ترقيم الصفحات.

- العمود الأول هو اسم السجل وهو الرابط. لا تعمل عمود Open لحاله.
- الأرقام والكلفة بكلاس `number`، محاذاة للنهاية.
- التاريخ دايماً 28 Dec 2026 (`date:'d MMM y'`). ممنوع 12/28/26.
- كبستين كحد أقصى بالصف، بحجم `small`.
- القيمة الفاضية شرطة —، والفني الفاضي Unassigned.
- على الموبايل الجدول بيتحرك أفقياً داخل `table-wrap` والصفحة نفسها لأ.

</div>

```html
<div class="table-wrap">
  <table>
    <thead><tr><th scope="col">Order</th><th scope="col">Due date</th><th scope="col" class="number">Cost (JOD)</th></tr></thead>
    <tbody>
      <tr *ngFor="let w of page.items">
        <td><a [routerLink]="['/work-orders', w.id]">#{{ w.id }} {{ w.title }}</a></td>
        <td>{{ w.dueDate | date:'d MMM y' }}</td>
        <td class="number">{{ w.actualCost === null ? '—' : (w.actualCost | number:'1.2-2') }}</td>
      </tr>
    </tbody>
  </table>
</div>
```

<div dir="rtl">

### الرسائل

رسالة نتيجة أو تنبيه أعلى المحتوى اللي بتخصّه.

- النجاح والمعلومات `role="status"`، والخطأ `role="alert"`.
- نفس فعل الكبسة: Create work order بتعطي Work order #118 created.
- الخطأ جملتين: شو صار، وكيف ينحل. لا تعرض رسالة السيرفر الخام ولا رقم 500.
- الخطأ بضل ظاهر لحد ما ينحل، ما بيختفي لحاله.

</div>

```html
<p class="notice success" role="status" *ngIf="message">{{ message }}</p>
<p class="notice error" role="alert" *ngIf="error"><strong>The photo was not uploaded.</strong>Use a JPG or PNG file, then try again.</p>
```

<div dir="rtl">

### نافذة التأكيد

نافذة تأكيد قبل أي إجراء ما بيرجع، وبتستبدل `window.confirm`. مكوّن جديد مش موجود بالمشروع حالياً.

- استخدم عنصر `<dialog>` مع `showModal()`، بيعطيك حبس التركيز و Escape جاهزين.
- العنوان سؤال فيه اسم الشي، والنص بيحكي النتيجة.
- كبسة الرجوع بتحكي شو بضل: Keep order. ما نستخدم Cancel لأنها بتلخبط مع إلغاء الأمر.
- التركيز بيبدأ على كبسة الرجوع مش الخطرة.
- لا تأكيد على الأشياء العادية مثل Save أو Mark read.

</div>

```html
<dialog #confirmCancel class="dialog" aria-labelledby="cancel-title">
  <h2 id="cancel-title">Cancel work order #{{ order.id }}?</h2>
  <p>The asset goes back to Active. You can't reopen a cancelled order.</p>
  <div class="actions">
    <button type="button" class="quiet" autofocus (click)="confirmCancel.close()">Keep order</button>
    <button type="button" class="danger solid" (click)="confirmCancel.close(); cancel()">Cancel order</button>
  </div>
</dialog>
```

<div dir="rtl">

### الحالة الفاضية

شاشة ما فيها بيانات، مع الخطوة الجاية.

- فرّق بين حالتين: ما في نتائج للفلتر (Clear filters)، وما في بيانات أصلاً (Register asset).
- أثناء التحميل اعرض Loading work orders… مع `aria-live="polite"`، ولا تعرض الحالة الفاضية قبل ما يخلص التحميل.

</div>

```html
<div class="empty">
  <h2>No work orders match these filters</h2>
  <p>Try another status or clear the filters.</p>
  <button type="button" (click)="reset()">Clear filters</button>
</div>
```

<div dir="rtl">

### القائمة الجانبية

القائمة الجانبية بلون `asphalt`، وعلامة `signal` الصفرا على الصفحة الحالية.

- الأصفر هون فقط: الصفحة النشطة، العدّاد، وحلقة التركيز.
- كل دور بشوف روابطه فقط. الفني ما بشوف Administration.
- الأيقونات Material Symbols بحجم 20px، بدل الرموز ▥ ◫ ◉.
- بالموبايل بتنقلب لشريط أفقي أعلى الصفحة، مثل السلوك الحالي.

</div>

```html
<a routerLink="/dashboard" routerLinkActive="active" ariaCurrentWhenActive="page">
  <span class="icon" aria-hidden="true">dashboard</span>Dashboard
</a>
```

<div dir="rtl">

### دبوس الخريطة

دبوس أمر العمل على خريطة Leaflet، والرقم جواته هو درجة الأولوية.

- استخدم `L.divIcon` بكلاس `pin` و `data-priority`، بدل ألوان مكتوبة بملف TypeScript.
- إطار أبيض وخط غامق حوله عشان يبين فوق أي لون خريطة.
- مفتاح الألوان ظاهر دايماً فوق الخريطة.
- كل شي على الخريطة لازم يكون موجود بقائمة تحتها، لأن الخريطة ما بتنقرا بقارئ الشاشة.

</div>

```ts
const level = { Low: 1, Medium: 2, High: 3, Urgent: 4 }[order.priority];
const icon = L.divIcon({
  className: '',
  html: `<span class="pin" data-priority="${order.priority}"><span>${level}</span></span>`,
  iconSize: [30, 30],
  iconAnchor: [15, 36],
});
```

<div dir="rtl">

## حالات كل عنصر بينكبس

| الحالة | شو بيتغيّر |
| --- | --- |
| Hover | الأساسية `brand-hover`، والثانوية خلفية `brand-soft` |
| Pressed | الأساسية `brand-press` |
| Focus | حلقة 3px بلون `focus`، وداخل القائمة `signal` |
| Busy | دائرة تحميل ونص Saving… مع `aria-busy` |
| Disabled | خلفية `surface-sunken` ونص `ink-muted` وسبب مكتوب جنبها |

الحركة 120ms على اللون فقط. ممنوع تكبير أو رفع عند hover. واحترم `prefers-reduced-motion`.

</div>

<div dir="rtl">

## الموبايل والميدان

- شاشات الفني والمفتش بتنصمم على عرض 375px أولاً: QR scanner و New inspection و My work orders.
- كل كبسة بالموبايل 48px على الأقل، وبعرض كامل بالنماذج.
- الشاشة بتشتغل بإيد وحدة: الكبسة الأساسية تحت آخر حقل.

</div>

<div dir="rtl">

## الأيقونات

- مكتبة Material Symbols Outlined بحجم 20px. الباك إند بيخزّن أسماءها أصلاً بـ `IconName`: `event_seat` للمقعد، `light` للإنارة، `signpost` للإشارة، `delete` للحاوية، `directions_bus` للمظلة، `park` للأحواض.
- نفس أيقونة نوع الأصل بالقائمة والخريطة والتفاصيل.
- الأيقونة دايماً معها نص. إذا لحالها لازم `aria-label`.
- ممنوع emoji وممنوع رموز نصية مثل ＋ و → و ▥.

</div>

<div dir="rtl">

## النصوص

- نحكي للموظف شو بصير بلغته: Only your open work orders appear here.
- ممنوع يظهر للمستخدم: أرقام FR، كلمة demo، transitions، أو اسم enum ملزوق مثل InProgress.
- الخطأ بيحكي شو صار وكيف ينحل، بدون Oops وبدون اعتذار.

</div>

<div dir="rtl">

## إمكانية الوصول

- تباين النص 4.5:1 على الأقل، والحدود والأيقونات 3:1. أزواج الألوان المذكورة بوصف كل متغير محسوبة ومحققة لهالشرط.
- كل الصفحة لازم تشتغل بـ Tab و Enter و Escape.
- لا تشيل `outline` بدون بديل.
- كل صورة لها `alt` بيوصفها: Lamp cover after repair.

</div>

<div dir="rtl">

## كبسات كل صفحة

| الصفحة | الأساسية | الباقي |
| --- | --- | --- |
| `dashboard` | Register asset للأدمن فقط | رابط All work orders |
| `login` و `maintenance-access` | Sign in | ما في |
| `my-profile` | Save changes | ما في |
| `users-list` | Create user | Edit داخل الصف |
| `create-user` | Create user | Back to users |
| `edit-user` | Save changes | Back to users |
| `asset-types-management` | Add asset type | ما في |
| `districts-management` | Add district | ما في |
| `assets-list` | Register asset للأدمن فقط | فلاتر البحث |
| `assets-map` | ما في | مفتاح الأولوية ظاهر |
| `asset-details` | New inspection | Edit asset ثانوية، و Retire asset شكلها `danger` |
| `create-asset` | Register asset | Back to assets |
| `edit-asset` | Save changes | Back to asset |
| `qr-labels` | Print label | ما في |
| `qr-scanner` | Start camera بحجم `large` | Find asset |
| `scan-result` | New inspection بحجم `large` | Scan another asset |
| `new-inspection` | Save inspection بحجم `large` | Add photo |
| `work-orders-list` | ما في، لأن الأمر بينعمل من الفحص | Apply filters ثانوية، و Clear شكلها `quiet` |
| `my-work-orders` | إجراء أول أمر بالقائمة فقط | باقي الأوامر كبساتها ثانوية |
| `work-order-details` | حسب [جدول الحالات](#كبسات-أمر-العمل-حسب-الحالة) | Back to work orders |
| `create-work-order` | Create work order | Back to inspection |
| `notifications` | ما في | Mark read شكلها `quiet` |
| `maintenance-reports` | ما في | Export CSV |
| `audit-logs` | ما في | بحث فقط |
| `public-damage-report` | Submit report | ما في |
| `citizen-reports-management` | ما في | كبسات الصف `small`، وأسماؤها بعد ما تتوحد الحالات |

</div>

<div dir="rtl">

## قائمة فحص قبل كل PR

المبرمج بفحص، والمراجع بيرفض الـ PR إذا في بند ناقص.

### الألوان والأبعاد

- [ ] ما في hex جديد. افحص بالأمر: `git diff main -- "*.css" "*.html" "*.ts"` ودوّر على `#`.
- [ ] كل مسافة وزاوية من المتغيرات.

### الكبسات

- [ ] كبسة `primary` وحدة بالشاشة.
- [ ] كل كبسة نصها فعل + اسم.
- [ ] كل `<button>` له `type`.
- [ ] الإرسال بيعطّل الضغط المتكرر وبيعرض Saving….
- [ ] الإجراء اللي ما بيرجع بيمر على `ConfirmDialog`.

### الحالات الأربع لكل صفحة

- [ ] تحميل، وفاضي، وخطأ، وبيانات. جرّبهم الأربعة.

### العرض

- [ ] جرّب 375px و 768px و 1280px. الصفحة ما بتتحرك أفقياً.
- [ ] جرّب اسم طويل، وقيمة فاضية، ورقم كبير.

### الكيبورد

- [ ] مشّي الصفحة كلها بـ Tab، وحلقة التركيز باينة بكل خطوة.
- [ ] كل حقل له `label`، وكل خطأ مربوط بحقله.

### المراجعة

- [ ] أرفق صورة ديسكتوب وصورة موبايل بالـ PR.

</div>

<div dir="rtl">

## التعديلات المطلوبة على الكود الحالي

الترتيب مهم: البنود الثلاثة الأولى بـ PR واحد وبشخص واحد، وبعدها كل واحد بيعدّل صفحاته.

| الترتيب | المشكلة الحالية | التعديل | المكان |
| --- | --- | --- | --- |
| 1 | الألوان مكتوبة hex بكل مكان | ضيف ملف المتغيرات وحمّله أول شي | خطوات [التركيب](#التركيب-مرة-وحدة-ومن-شخص-واحد) |
| 2 | أخضر `#0b6252` بالصفحات العامة وتركواز `#087f86` بالصيانة | كله `brand` | `styles.css` و `maintenance.css` |
| 3 | كبسة بدون كلاس بتطلع خضرا بالصفحات العامة ورمادية بالصيانة | بدون كلاس تعني ثانوية بكل مكان، وضيف `primary` لكبسات الحفظ والإنشاء | الملفين + كل القوالب |
| 4 | شارات الصيانة كلها بدون لون | ضيف `[attr.data-status]` و `[attr.data-priority]` | `work-order-list-panel` و `work-order-details` |
| 5 | Cancel order بيستخدم `window.confirm` | `ConfirmDialog` | `work-order-details.component.ts` |
| 6 | Retire asset بشكل كبسة ثانوية عادية | `danger` مع `ConfirmDialog` | `asset-details` |
| 7 | ألوان الأولوية مكررة بالـ HTML والـ TypeScript | متغيرات `priority-*` وكلاس `pin` | `my-work-orders` |
| 8 | عناوين فيها FR-19 و MAINTENANCE · WORKFLOW | احذفها | صفحات الصيانة |
| 9 | نفس الإجراء باسمين: Start work و Start repair | repair بكل مكان | `asset-details` و `scan-result` |
| 10 | خانة Maintenance work orders فيها سهم بدل رقم | اعرض العدد أو احذف الخانة | `dashboard` |
| 11 | رموز نصية بدل الأيقونات | Material Symbols | `app.component.ts` |

### اختلاف أسماء بين الفرونت والباك

بلاغات المواطنين بالبيانات التجريبية حالاتها In review و Resolved، والباك إند معرّف New و Converted و Dismissed. الدليل ماشي على أسماء الباك إند، ولازم الفريق يثبّت النسخة النهائية قبل الربط.

</div>
