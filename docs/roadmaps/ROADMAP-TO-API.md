# خارطة الطريق حتى بدء بناء API

**الملف المرجعي:** `docs/roadmaps/ROADMAP-TO-API.md`  
**المشروع:** SupermarketSystem  
**الهدف:** اعتماد Domain، بناء نماذج EF Core والتحقق منها، ثم مراجعة migrations واختبار قاعدة البيانات قبل بدء API.

> **تحديث حوكمي معتمد — TD-54 (2026-12-24):** أي نص أدناه يجعل اعتماداً مستقلاً للمخطط الفيزيائي شرطاً لبدء EF Core أو migrations أصبح مستبدلاً. المرحلة 7 لم تعد بوابة EF مستقلة؛ تعتمد المرحلة 9 على اعتماد Domain والعلاقات ثم التحقق الفعلي من EF model. تحفظ سجلات المرحلة 7 وTD-32/TD-52 كتاريخ ومتطلبات نزاهة وSQL Server، لا كشرط بدء منفصل. يبقى توليد migration بعد تحقق النموذج، ومراجعة SQL، واختبار التكامل، وموافقة المالك قبل التطبيق.

## خطة تنظيف وثائق المخطط الفيزيائي

هذه خطة توثيقية فقط؛ لا تغيّر Domain أو EF Core أو اختبارات SQL. تُنفذ كدفعة تنظيف واحدة بعد جرد الروابط والمتطلبات، ولا يُحذف ملف قبل نقل أي قاعدة عمل أو علاقة لازمة منه إلى مصدرها النطاقي.

1. **جرد الاعتماديات قبل الحذف:** افحص روابط Markdown ومستهلكي الملفات داخل الحل والاختبارات. لا تحذف ملفاً تستخدمه اختبارات قائمة قبل إزالة اعتماد الاختبار أو نقله إلى تحقق من EF model. حالياً `ArchitectureRulesTests.cs` يقرأ TD-32B/C/F/G/H/I/J/K، و`37-physical-check-source-manifest.csv`، كما تقرأ اختبارات SQL Server ملفات سجلات الأعمدة من `approval-packages`؛ حذف هذه الملفات الآن يكسر الاختبارات.
2. **تثبيت المصادر النطاقية:** اجعل TD-14 مصدر العلاقات المنطقية، وTD-15–TD-23 مصادر متطلبات المجال والقيود ذات المعنى التجاري. انقل إليها فقط المتطلبات الصالحة التي لا توجد حالياً، دون نسخ تعريفات الجداول والأعمدة.
3. **فصل التحقق عن السجلات:** بعد موافقة تغيير نطاق الاختبارات، أزل تبعيات الاختبارات على سجلات Physical Schema واستبدلها بتحقق من Domain/EF metadata وقيود التكامل. هذا اعتماد على الكود خارج نطاق تنظيف الوثائق الحالي؛ لذلك لا تُحذف الملفات التي تستهلكها الاختبارات في هذه الدفعة.
4. **إزالة مواد السجل الفيزيائي:** بعد فصل الاعتماديات ونقل المتطلبات، احذف TD-13 كجرد جداول، TD-32/TD-32A–M، سجلات approval-packages، وعمليات التدقيق TD-41–TD-52 التي غرضها الأساسي تتبع الإغلاق الفيزيائي. احتفظ بقرارات مستقلة ذات قيمة مجال/معمارية مثل TD-41 snapshot design وTD-53 composite-FK decision، بعد إزالة اعتمادها على سجل الإغلاق.
5. **تنظيف الوثائق المختلطة وتوحيد الحوكمة:** اختصر TD-24 وTD-26 وTD-30–TD-35 ومراجعات Phase 7، مع حفظ متطلبات المجال وSQL Server والنزاهة والتزامن. اجعل TD-54 مرجع السياسة الوحيد، واحذف المرحلة 7 كمرحلة اعتماد فيزيائي، وأعد ربط المرحلة 8 بمراجعة Domain والمرحلة 9 ببناء والتحقق من EF model والمرحلة 10 بالمigrations ومراجعة SQL واختبارات قاعدة البيانات.
6. **إزالة المراجع والتحقق:** حدّث الروابط والإحالات بعد الحذف، وابحث في المستودع عن `Physical Schema`, `schema approval`, `register`, `reconciliation` و`DDL design`. صنّف الباقي إلى متطلبات SQL Server/نزاهة فعلية أو تاريخ ضروري. تحقق من الروابط وبقاء كل متطلب منقول في مصدر واحد.

**العائق الحالي:** إكمال الحذف النهائي يتطلب إزالة اعتماد اختبارات المصدرية على سجلات Physical Schema، وهو تغيير اختبار/كود خارج نطاق تنظيف الوثائق الذي حددته. حتى حسم هذا الاعتماد، تبقى الملفات التي تستهلكها الاختبارات محفوظة ولا تُعد جزءاً من المنهج النشط.

**سجل التنفيذ — 2026-12-24:** اكتمل جرد أولي للاعتماديات ولم تُحذف أي وثيقة. `ArchitectureRulesTests.cs` يقرأ TD-32B/C/F/G/H/I/J/K وTD-37؛ واختبارات SQL Server تقرأ ملفات الأعمدة من `approval-packages` في ثمانية اختبارات، كما يفعل `PersistenceModelFieldParityTests`. حذف هذه المصادر الآن سيكسر الاختبارات. الخطوة التالية قبل الحذف هي استبدال تبعيات الاختبارات بتحقق مناسب من EF model وعقود قاعدة البيانات، ثم إعادة فحص الروابط. لا تغييرات اختبارية أو تطبيقية نُفذت ضمن سجل هذا التحديث.

**معيار الإغلاق:** لا توجد مرحلة أو موافقة مستقلة للمخطط الفيزيائي في التعليمات النشطة؛ المتطلبات المجالّية والنزاهة محفوظة في مصدرها؛ الملفات ذات الغرض الفيزيائي البحت غير المستهلكة حُذفت؛ الروابط سليمة؛ ونتائج البحث النهائي موثقة هنا. لا يُعلن الإغلاق قبل إنجاز البنود الستة والتحقق منها.

## قواعد التنفيذ

1. تنفيذ المراحل بالترتيب، وعدم تجاوز مرحلة قبل إغلاق شروطها.
2. إنشاء PR واحد فقط في كل مرة.
3. عدم دمج أي PR قبل مراجعة التغييرات ونجاح الاختبارات المطلوبة.
4. عدم تغيير قرارات العمل المعتمدة أو إعادة فتحها دون وجود تعارض موثق.
5. اتباع TD-54: Domain-First ثم EF Core conventions والتحقق من النموذج، ثم migrations ومراجعة SQL واختبارات التكامل وموافقة المالك قبل التطبيق.
6. عدم اعتبار اختبار DDL معزول دليلًا على أن المخطط الإنتاجي قد نُشر أو اعتُمد.
7. تحديث سجلات التدقيق وملف TD-52 بناءً على أدلة فعلية فقط.

## المراحل التنفيذية

### المرحلة 1 — F-47-02 / F-47-03 — مكتملة
- PR #286 مدموج في 2026-12-07.
- اختبارات SQL Server 2025 تحققت من مفاتيح RefundTenderAllocations المركبة والمقيدة بالفرع، وعلاقات PaymentReconciliationLines الاختيارية، وسلوك NULL وNO ACTION.
- تم إصلاح حالات الاختبار التي كانت تفشل قبل الدمج، ونجحت فحوص CI على رأس PR.

**شرط الإغلاق:** متحقق — الدمج والأدلة موثقان في TD-47 وTD-52.

### المرحلة 2 — F-47-05 / F-47-06 — مكتملة
- PR #287 مدموج في 2026-12-06.
- تم التحقق من مصفوفة علاقات Actors في Central وBranch، بما فيها FKs الخاصة بمستخدمي Central وموظفي Branch المنقولين إلى Central، مع nullability وNO ACTION.
- تم تنفيذ اختبارات قيود Payments/Refunds، حالات NULL والحدود، وأسماء القيود وحالة enabled/trusted.
- تم إصلاح فجوة تطابق TD-36/TD-37 لضمان تطابق predicates في السجلين معاً.

**شرط الإغلاق:** متحقق — SQL Server 2025 وCI ناجحان، والأدلة موثقة في TD-47 وTD-52.

### المرحلة 3 — إغلاق بقية علاقات وقيود Payments — مكتملة على مستوى التصميم والعقود الفيزيائية
- تمت مراجعة F-47-01 إلى F-47-07؛ لا توجد فجوة تصميمية متبقية في نطاق Payments/Refunds.
- PR #286 يغطي F-47-02/F-47-03، وPR #287 يغطي F-47-05/F-47-06؛ الأدلة السابقة لـ F-47-01 وF-47-07 موثقة في TD-47/TD-52، وF-47-04 قرار نموذج معتمد ومغطى باختبارات Domain/عقود ذات الصلة.
- لا تُحوّل بوابات التشغيل إلى ادعاء اكتمال: typed-source validation، حدود الاسترداد لكل tender والتزامن، صلاحيات التطبيق، provider adapter/security/retention تبقى مسؤوليات Application/Worker وتُختبر عند بناء تلك الطبقات.
- لا توجد علاقات عابرة لقواعد البيانات؛ تبقى مفاتيح المصدر متعددة الأنواع محكومة بالتحقق الذري حسب التصميم.

**شرط الإغلاق:** متحقق بالنسبة لتدقيق التصميم والعقود الفيزيائية؛ تبقى بوابات التشغيل مؤجلة إلى مرحلة تنفيذ Application/Workers ولا تمنح اعتماد المخطط الإنتاجي.

### المرحلة 4 — استكمال تدقيق F-41 إلى F-51 — مكتملة (2026-12-13)
- تمت مراجعة دفعات التدقيق الإحدى عشرة TD-41 إلى TD-51 وتأكيد وجود سجل تدقيق لكل نطاق.
- اكتمل ربط مصدر جميع عناصر الجرد: **227/227**، مع تغطية مواصفات الجداول الفيزيائية **226/226**؛ ويبقى `operations.PayrollTrackingRecords` موثقاً كعنصر غير فيزيائي مؤجل، لا كجدول مفقود.
- لكل Finding غير حارس في TD-52 قرار/Disposition موثق: **49/49**؛ كما أن F-50-05 موثق كحارس نطاق إصدار (release guardrail).
- تمت مراجعة مصفوفات Central/Branch، وحدود الملكية والإسقاط، ومفاتيح/FKs المركبة، وقيود CHECK، والفهارس، وعقود JSON/الأحجام والإصدارات، وسجلات TD-36/TD-37 وفق سجلات الدفعات.
- تم توثيق العناصر التي لا يمكن فرضها بـ DDL كبوابات Application/transaction/runtime بدلاً من اختراع FK أو CHECK غير صحيح أو الادعاء بأنها مثبتة في قاعدة البيانات.
- أُدرجت نتائج الأدلة المتاحة في TD-41..TD-51 وTD-52، بما فيها أدلة PRs #294–#307، دون اعتبار اختبارات DDL المعزولة اعتماداً للمخطط الإنتاجي.

**حدود الإغلاق:** إغلاق المرحلة 4 يعني اكتمال أعمال التدقيق والتصنيف والتوثيق فقط. لا يعني إغلاق Findings في المرحلة 5، ولا اكتمال أدلة SQL Server 2025، ولا اعتماد مخططي Central وBranch. وفق TD-52 §2.E بعد PR #313: لا توجد Findings بلا Disposition؛ 43 لها دليل SQL Server 2025 كلي أو جزئي، وأربع Findings لها بوابات non-DDL/runtime صريحة (F-46-04 وF-47-04 وF-48-03 وF-51-04). F-41-03 مغطاة بمصفوفة العلاقات، وF-51-05 معتمدة حوكميًا ولا تحتاج دليل SQL، وF-50-05 حارس إصدار. لا يوجد أي Finding مغلق رسميًا قبل اعتماد الحزمة كاملة.

**شرط الإغلاق:** متحقق — جميع دفعات F-41 إلى F-51 وسجل الحالة الموحد موثقة؛ تنتقل الأعمال المتبقية إلى المرحلتين 5 و6 دون إعادة فتح التدقيق المكتمل إلا عند ظهور تعارض أو دليل جديد.

### المرحلة 5 — إغلاق جميع Findings في TD-52
- مراجعة جميع Findings المفتوحة.
- **تحديث 2026-12-13 (PR #307):** أُضيف دليل SQL Server 2025 لعلاقات F-41-01 المركبة، مع دليل جزئي لفهرس F-41-02 filtered unique. تم تحديث TD-41 وTD-52؛ لا تُعد هذه الخطوة إغلاقاً نهائياً للمرحلة، لأن بوابات نشر اللقطة الذري ووجود لقطة واحدة بعد التفعيل والتزامن ما زالت مفتوحة.
- **تحديث 2026-12-13 (تاريخي):** تم توثيق اختبارات SQL Server 2025 لـ F-42-01/02/03 وF-43-01/02/03 وF-50-01..04. وسّع PR #315 دليل F-43-03 إلى 11 قيداً وفرض تغطية أسماء CHECK في TD-36/TD-37. تم استكمال مطابقة F-43-03 لاحقاً في تحديث 2026-12-15 الموضح أدناه.
- التأكد من عدم وجود تعارض بين ملفات التصميم.
- إغلاق ملاحظات JSON والـ payloads وإصدارات البيانات.
- إغلاق ملاحظات CHECK وCode Registry.
- إغلاق ملاحظات Lifecycle وConcurrency وRetention.
- التحقق من عدم وجود عناصر مؤجلة غير موثقة.

**التقدم الحالي — تحديث 2026-12-15:** جميع الـ49 Finding غير الحارسة لها disposition تصميمي موثق؛ 43 لها دليل SQL Server 2025 كلي أو جزئي. تبقى أربع Findings ذات بوابات non-DDL/runtime صريحة: F-46-04 وF-47-04 وF-48-03 وF-51-04. F-41-03 مغطاة بمصفوفة العلاقات، وF-51-05 معتمدة حوكميًا. F-41-02 لديها الآن دليل SQL Server 2025 transaction-contract في PR #331 (111/111 Physical Schema tests)، يغطي النشر الذري والتراجع والتزامن وإعادة ربط/إبطال الجلسات؛ تبقى اختبارات تكامل خدمة Application الإنتاجية مطلوبة عند تنفيذها. أما F-43-03 فأصبحت مغطاة بالكامل على مستوى أسماء CHECK: 77/77 معرفاً من TD-32C لها مراجع في اختبارات SQL Server 2025 عبر ستة ملفات اختبار، مع استكمال اختبار NULL للحقول nullable ورفض 255 في PR #330؛ نجح CI الخاص به (107/107 Physical Schema و42/42 Architecture)، وأصبح الدليل مقبولاً. لا يوجد أي Finding مغلق رسمياً قبل اعتماد الحزمة كاملة.

**شرط الإغلاق:** صفر Findings مفتوحة تمنع اعتماد المخطط.

### المرحلة 6 — التحقق الشامل باستخدام SQL Server 2025
<badge>مكتملة — 2026-12-13</badge>
- اكتمل تشغيل حزمة CI النهائية بعد PR #315 على SQL Server 2025 17.x.
- SQL Server 2025 Physical Schema Integration Tests: **97/97 ناجحة**.
- Central SQL Server Integration Tests: **2/2 ناجحة**.
- Central Domain: **68/68**، Branch Domain: **178/178**، Architecture: **41/41**.
- اكتمل `dotnet build` و`dotnet test` للمشاريع المضمنة في مسار CI، ونجح NuGet license audit.
- فُرضت مطابقة مراجع CHECK المسماة في TD-32A إلى TD-32M مع TD-36 وTD-37، وعولجت فجوات Product Catalog وProcurement source registry.
- حُفظت الأوامر والنتائج والنطاق والقيود في `docs/evidence/phase-6-sqlserver-2025-evidence.md`.

**حدود الاعتماد:** هذه المرحلة تثبت نجاح اختبارات عقود SQL Server 2025 المعزولة والاختبارات المعمارية/الوحدوية الحالية. لا تثبت نشر DDL إنتاجي أو تطابق EF Core/Migrations؛ لا توجد Migrations بعد. تتم مطابقة DDL الإنتاجي بعد بناء Configurations/Migrations في المرحلتين 9 و10، ولا تمنح هذه المرحلة اعتماد المخطط الفيزيائي النهائي.

### المرحلة 7 — اعتماد المخطط الفيزيائي لـ Central وBranch
**الحالة بعد TD-54:** أُلغيت كبوابة مستقلة لبدء EF Core. تفاصيلها أدناه سجل تاريخي لمراجعة SQL Server والعلاقات والقيود، وليست شرطاً مسبقاً للتنفيذ. لا تفسر حالات «قيد التنفيذ» القديمة كحالة بوابة نشطة.
<badge>قيد التنفيذ — مراجعة وتسوية المخططين، اعتماد المالك لم يصدر</badge>
- بدأ فحص حزمة TD-32A..TD-32M وسجلي TD-13/TD-14 وTD-52 بعد إغلاق المرحلة السادسة.
- تأكدت مراجعة الجرد من وجود 226 مواصفة جدول فيزيائية ضمن 227 مدخل جرد؛ `operations.PayrollTrackingRecords` عنصر مؤجل بلا تعريف فيزيائي، وليس جدولاً ناقصاً. `payments.RefundAttempts` مستبعد من الإصدار الأول ولا يُضاف دون قرار جديد.
- أُنشئ تقرير مراجعة الجاهزية الأولية، ثم استُكمل بتقرير التسوية الموحد `docs/technical-design/reviews/2026-12-13-phase-7-consolidated-reconciliation.md` ومصفوفة المصدر التفصيلية `docs/technical-design/reviews/2026-12-13-phase-7-td13-table-source-crosswalk-matrix.md`.
- أُضيفت مراجعة تسوية موحدة في `docs/technical-design/reviews/2026-12-13-phase-7-consolidated-reconciliation.md`: حُددت 228 خانة مسماة في TD-13 (227 مدخلاً فعلياً للجرد + مقترح RefundAttempts مستبعد؛ وتشمل الـ227 عدد 226 جدولاً فيزيائياً وعنصر Payroll مؤجلاً)، وصُححت مخالفة RESTRICT/NO ACTION، واكتمل توثيق إسقاط تأكيد MaintenanceWorkLogs في Branch ومصفوفة علاقته في TD-14، وصُححت إحالات أقسام TD-32L/TD-32M، وتسوت ملاحظة العدد القديمة في TD-46 مع الجرد الحالي وTD-52.
- فُحصت الأسماء الـ22 التي لم تظهر في البحث الحرفي داخل TD-32A..TD-32M؛ جميعها لها مصادر موثقة في TD-16..TD-23 أو TD-12 أو سجلات TD-41..TD-51 ومصفوفة المطابقة. ليست جداول ناقصة، ولا يلزم إنشاء تعريفات مكررة لها.
- كُشفت أرقام أقسام مكررة في TD-32B وTD-32D وTD-32E، وأُعيدت تسمية الإضافات اللاحقة كملاحق A/B/C مع تحديث الإحالات في TD-16 وTD-24 وTD-36 وTD-41 وTD-44 وTD-48 وTD-52 وTD-32M. كما سُوّيت صياغة دليل F-41-01/F-41-02 مع نتائج PR #307، وفُصلت بوابات F-48-03/F-51-04 التشغيلية عن أدلة SQL row-local.
- امتد تدقيق ترقيم الأقسام إلى TD-13 وTD-14 وTD-22 وTD-24 وسجل TD-32؛ أزيلت التكرارات مع الحفاظ على أرقام الأقسام التاريخية التي تستند إليها الإحالات الخارجية. كما تأكد ظهور جميع جداول المخزون الـ36 في TD-32E/TD-32L/TD-32M. اكتمل فحص ملفات التصميم الـ68 ولم تبقَ عناوين أقسام مرقمة مكررة؛ مصفوفة المطابقة تحتوي 228/228 معرف جدول فريداً. كما تظهر جميع المعرفات الـ228 في مصفوفة العلاقات TD-14؛ هذا إثبات تتبع للعلاقات وليس اعتماداً نهائياً لكل مفتاح أو قيد.
- صُنفت بوابة Offline credential verifier وبوابات TD-52 التشغيلية كأدلة أمن/تنفيذ لاحقة دون إغلاقها أو اختراع DDL لها. مقترح التهديد أصبح أساس التصميم الأمني المعتمد من المالك بتاريخ 2026-12-15 والمثبت في TD-32D وTD-52؛ لكن مراجعة بيئة النشر والخوارزميات/المكتبة وOS keystore/TPM وحيازة/استعادة المفاتيح واختبارات الأمن وRuntime ما زالت مطلوبة قبل التنفيذ أو تفعيل Offline. لا يزال الاعتماد النهائي المنفصل لـ Central وBranch مطلوباً.
- **قرار المالك بتاريخ 2026-12-13:** اعتماد تصنيف F-46-04 وF-47-04 وF-48-03 وF-51-04 كبوابات Application/Worker تُنفذ وتُختبر في مراحل تنفيذها، وليست موانع لاعتماد المخطط لمجرد أنها تحتاج أدلة Runtime. لا يعني القرار إغلاق أي Finding؛ تبقى اختبارات persistence/transaction/concurrency/provider/retention إلزامية ويجب توثيق أدلتها قبل إغلاق بوابة التنفيذ المعنية. هذا القرار لا يلغي بوابة أمن Offline credential verifier ولا يجيز اعتماد Central/Branch أو بدء EF Core/Migrations.
- PR #318 أضاف تصحيحات تسوية للمفاتيح المركبة ومصدر دفعات المخزون، إسقاط تأكيد الصيانة، مراجع TD-24/TD-36/TD-37، واختبارات SQL Server 2025 إضافية. نجحت CI على SQL Server 2025 **102/102**، Architecture **41/41**، وبقية اختبارات .NET **248/248**، وفحص تراخيص NuGet؛ الإجمالي **391/391**. تفاصيل الأدلة في `docs/evidence/phase-7-supplier-return-maintenance-contract-evidence-2026-12-13.md`.
- عولج تعارض ترتيب الاختبارات في TD-32K: اختبار EF Core لـ `LocalizedString` مؤجل للمرحلة 9 بعد اعتماد المخطط، بينما تظل اختبارات Domain وSQL Server المباشرة ضمن بوابة التصميم.
- المراجعة الأولية كشفت أن الحزمة لا تزال غير جاهزة لاعتماد شامل: TD-32L موسوم Draft، وTD-32I/TD-32J/TD-32K ما زالت بصيغ Implementation baseline / final cross-schema reconciliation pending. قرار أساس تصميم Offline credential verifier أصبح معتمداً من المالك؛ بوابة التنفيذ/التفعيل ما زالت مفتوحة لمراجعة النشر والمفاتيح والاختبارات.
- **تحديث F-43-03 — 2026-12-15:** أثبتت مطابقة شاملة لملفات الاختبار أن جميع 77/77 أسماء CHECK في TD-32C لها تغطية مصدرية في اختبارات Procurement، مع positive/negative cases وenabled/trusted metadata. حُسّنت حالات nullable code fields لتقبل NULL، وأضيف رفض 255. نجح CI في PR #330 (107/107 Physical Schema و42/42 Architecture)، وأصبحت الإضافات معتمدة كدليل. F-41-02 لديها دليل transaction-contract في PR #331؛ تبقى تكاملات خدمة Application الإنتاجية مفتوحة ولا يُدّعى أن الاختبار التجريبي هو كود إنتاج.
- **تحديث 2026-12-15 — تدقيق إحالات الجرد:** تمت مراجعة 228 صفاً في مصفوفة TD-13 آلياً مقابل مصادر TD-32A..TD-32M؛ كُشفت فجوة تعريف فيزيائي كاملة لـ `pricing.BranchPricingSnapshots` وإحالة غير صحيحة لـ `payments.PaymentMethods` إلى TD-32H §2.3. أضيف تعريف BranchPricingSnapshots الكامل إلى TD-32F §15 بما يطابق TD-19 §3.3، وصُححت الإحالة إلى §2.1، مع مواءمة اختبار SQL Server 2025 لأنواع bigint/binary(32)/datetime2(3)/rowversion. هذا تدقيق مصدر/اتساق، وليس اعتماداً صفاً بصف لكل الجداول الـ226 ولا موافقة نهائية.
- **تحديث PR #333 — 2026-12-15:** دُمج PR #333 بالـ commit `17fa00235f42cb0998c33cb38ffe15f8e3861fad` بعد نجاح Build/.NET 10 وArchitecture وSQL Server 2025 Physical Schema وNuGet license audit. أُضيف `CK_BranchPricingSnapshots_VersionNumbers_Positive` إلى TD-36 وTD-37، وانتهى فشل Architecture الناتج عن غياب القيد من السجلين. لا يغيّر ذلك نطاق التدقيق السابق: لم تتم بعد مراجعة الحقول والمفاتيح والفهارس والقيود والدقة والإسقاطات صفاً بصف لكل الجداول الـ226.
- **تحديث 2026-12-15 — استكمال تدقيق إحالات المصدر:** تمت مطابقة أسماء الجداول في TD-13 مع مراجع TD-15..TD-23؛ أُضيفت إحالة TD-13 الدقيقة إلى 39 صفاً تمثل إضافات جرد لاحقة لم تظهر أسماؤها حرفياً في أقسام المصدر المنطقي القديمة. تأكد وجود 228/228 اسماً في TD-13 وTD-14. وأكد الفحص العكسي أن جداول Identity الخمسة المستبعدة موثقة كاستثناءات، وأن جداول المزامنة الأربعة مصدرها الفيزيائي TD-12. هذا تدقيق مصدر/تنقل وليس مراجعة حقول الـ226 جدول.
- لم يصدر اعتماد نهائي لـ Central أو Branch، ولم يُسمح ببدء EF Core أو Migrations. يلزم إكمال المراجعة صفاً بصف لكل جدول وعلاقة وفهرس وقيد ودقة وrowversion وحدود projection، ثم توثيق أي تصحيح وإصدار اعتمادين منفصلين.

**حدود التقدم:** هذا فحص جاهزية أولي للوثائق وموانع الاعتماد، وليس إثباتاً بأن كل تفاصيل الـ226 جدول تمت مراجعتها صفاً بصف أو أن المخططين معتمدان.

**شرط الإغلاق:** إكمال المراجعة التفصيلية، معالجة التعارضات، توثيق الاستثناءات، ثم اعتماد Central وBranch صراحةً وتحديث TD-52.
  
### المرحلة 8 — مراجعة اكتمال Domain Entities واستكمال النواقص
**الاعتمادية المحدّثة:** تعتمد EF Core على اعتماد Domain والعلاقات، لا على إغلاق اعتماد مستقل للمخطط الفيزيائي.
- تنفيذ مراجعة نهائية للـ Domain Model بعد اعتماد المخطط الفيزيائي لـ Central وBranch، وقبل بدء EF Core.
- إعداد مصفوفة ربط بين جداول المخطط المعتمد والـ Domain Entities/Aggregates/Value Objects الموجودة.
- تصنيف كل جدول: Domain Entity، أو Child Entity، أو Association/Join، أو Value Object ممثّل داخل كيان، أو Projection/Read Model، أو Persistence/Technical/Audit table؛ مع توثيق سبب عدم وجود Domain Entity مستقل عند الاقتضاء.
- تحديد الكيانات الناقصة فقط، وعدم إنشاء Entity آليًا لكل جدول.
- مراجعة اكتمال الخصائص والأنواع وGuid Primary Keys، وحالات Nullability والقيم الافتراضية حيث تنتمي إلى النموذج.
- مراجعة العلاقات وحدود Aggregate Roots وقواعد DDD، والتأكد من عدم تكرار الكيانات أو تمثيل علاقات غير صحيحة.
- مقارنة الـ Domain Model بالمواصفات والقرارات المعتمدة؛ لا تعِد تصميم أو كتابة الكيانات الموجودة لمجرد اختلاف أسلوب التنفيذ.
- استكمال النواقص والتعديلات الضرورية فقط، مع اختبارات Domain المناسبة وشرح عربي لمسؤولية وسبب كل نوع/كيان جديد.
- إصدار تقرير Entity Coverage يوضح الجداول وتصنيفها والكيانات المقابلة والفجوات والإجراءات ونتائج التحقق.

**شرط الإغلاق:** لا توجد فجوات غير مفسرة بين المخطط المعتمد والـ Domain Model؛ وكل جدول له تصنيف ومبرر، والكيانات المطلوبة مكتملة ومختبرة، وتقرير التغطية مراجع. لا يبدأ EF Core قبل اجتياز هذه البوابة.

### المرحلة 9 — بناء EF Core Configurations وDbContexts
**الاعتمادية المحدّثة وفق TD-54:** Domain → DbContexts/shared conventions → إعدادات strongly typed الضرورية → تحقق EF model. يلي ذلك توليد migration ومراجعة SQL واختبارات SQL Server؛ موافقة المالك مطلوبة قبل التطبيق.
- إنشاء CentralDbContext وBranchDbContext.
- إنشاء Entity Configurations لكل الكيانات المعتمدة.
- ضبط Primary Keys وForeign Keys وAlternate Keys والفهارس والقيود.
- تطبيق أنواع البيانات والدقة والأطوال والـ Nullability.
- الالتزام بأسماء EF Core conventions ما لم يوجد سبب موثق للتخصيص.
- الحفاظ على حدود Clean Architecture وعدم تسريب DbContext إلى طبقة الأعمال.

**شرط الإغلاق:** اكتمال Configurations واجتياز الاختبارات والتحقق من تطابق النموذج مع المخطط المعتمد.

### المرحلة 10 — إنشاء Migrations وقاعدتي البيانات
- إنشاء Migrations مستقلة لـ Central وBranch.
- مراجعة SQL الناتج قبل التنفيذ.
- إنشاء قاعدتي بيانات محليتين معزولتين من خلال Migrations بعد إغلاق بوابة اعتماد المخطط.
- التحقق من الجداول والعلاقات والقيود والفهارس الناتجة.
- اختبار تطبيق Migration على قاعدة فارغة.
- توثيق آلية التحديث والإصدار.
- لا يشمل ذلك تطبيق Migrations أو DDL على الإنتاج؛ تجهيز الإنتاج مؤجل إلى طلب المالك.

**شرط الإغلاق:** إنشاء القاعدتين بنجاح وتطابقهما مع المخطط الفيزيائي المعتمد.

### المرحلة 11 — بدء بناء API
- البدء بـ Central.Api وBranch.Api وفق حدود Clean Architecture.
- إعداد Dependency Injection وOperationContext والـ Clock abstractions.
- بناء Repositories وUnit of Work وفق العقود المعتمدة.
- تنفيذ Application Service للـ use case الأول بعد تجهيز عقود Repository وUnit of Work؛ ينسق الخدمة ولا ينقل قواعد المجال من Domain.
- تنفيذ Controller رفيع يربط HTTP بالـ Application Service، بعد استقرار عقد الخدمة.
- تنفيذ أول Vertical Slice محلي متكامل من Controller إلى قاعدة البيانات واختباراته.
- إضافة Validation وAuthorization ومعالجة الأخطاء والاختبارات.
- عدم بناء جميع الوحدات دفعة واحدة؛ التنفيذ تدريجيًا عبر PRs صغيرة قابلة للمراجعة.

**شرط الإغلاق:** تشغيل أول API flow متكامل مع قاعدة البيانات واختباراته.

## بوابة السماح ببدء API

لا يبدأ تنفيذ API قبل إغلاق المراحل 1–10، وبالأخص:
- اعتماد المخطط الفيزيائي لـ Central وBranch.
- اجتياز بوابة مراجعة Domain Entities واستكمال النواقص.
- نجاح Migrations على SQL Server 2025.
- نجاح اختبارات Architecture وIntegration المطلوبة.
- عدم وجود Findings تمنع التنفيذ.

## تعليمات إلزامية لأي AI ينفذ هذه الخارطة

- اقرأ هذه الوثيقة وTD-52 والوثائق المرتبطة بالمرحلة قبل تعديل الكود.
- نفّذ مرحلة واحدة في كل مرة.
- افحص حالة PRs المفتوحة قبل إنشاء أي PR جديد.
- لا تنشئ PR ثانيًا قبل إغلاق السابق.
- لا تدمج بنفسك دون مراجعة واعتماد.
- أبلغ عن الملفات المعدلة والاختبارات الفعلية ونتائجها.
- عند وجود نقص في الأدلة، اترك Finding مفتوحًا ولا تدّعِ إغلاقه.
- لا تبدأ المرحلة التالية إلا بعد تحقق شرط إغلاق المرحلة الحالية.
- في بوابة Domain Entities، لا تفترض أن كل جدول يحتاج Domain Entity؛ صنّف كل جدول ووثّق سبب وجود/عدم وجود تمثيل Domain مستقل.


## أسلوب العمل المعتمد لاستكمال المرحلة السابعة — ملزم لكل محادثة أو منفّذ

هذا القسم هو اتفاق العمل الحالي، ويُطبّق عند استئناف المشروع في محادثة جديدة دون مطالبة المالك بإعادة شرحه.

1. **العمل بحزمة واحدة:** لا تقسّم المهمة إلى تحديثات صغيرة متتابعة ولا تتوقف بعد كل Finding. اجمع الأعمال المتبقية المعروفة ضمن حزمة متكاملة قابلة للمراجعة، ونفّذها دفعة واحدة قدر الإمكان.
2. **منع التدقيق الدائري:** لا تُعد فتح قرار أو ملف أو Finding سبق حسمه لمجرد إعادة المراجعة. أعد فتحه فقط عند ظهور تعارض محدد أو دليل جديد يؤثر فعليًا في صحة المخطط، وسجّل سبب إعادة الفتح.
3. **فرز المتبقي حسب أثره:** افصل بين (أ) موانع اعتماد المخطط الفيزيائي، و(ب) أدلة SQL/التكامل المطلوبة للاعتماد، و(ج) بوابات Application/Worker المؤجلة لمراحل التنفيذ. لا تجعل اختبارات Runtime المؤجلة مانعًا للمرحلة السابعة إذا كان المالك قد اعتمد تصنيفها كبوابات تنفيذ لاحقة؛ ولا تدّعِ إغلاقها.
4. **عدم توسيع النطاق:** لا تضف تحسينات أو مهامًا جديدة غير لازمة لإغلاق المرحلة. لا تغيّر قرارات العمل المعتمدة إلا عند وجود سبب موثق وموافقة المالك عندما تكون الموافقة مطلوبة.
5. **PR واحد فقط:** افحص PRs وحالة CI أولًا. حافظ على PR واحد مفتوح في المستودع؛ أكمل الحالي وأصلح فشله ثم ادمجه بعد تحقق الشروط، وبعدها افتح PR التالي عند الحاجة. لا تترك PRs متوازية.
6. **الدمج مبني على دليل:** لا تدمج قبل نجاح الفحوص المطلوبة ومراجعة التغيير الفعلي. لا تعتبر حالة قيد التنفيذ نجاحًا، ولا تعتبر اختبار DDL معزولًا إثباتًا لنشر مخطط الإنتاج أو اعتماده.
7. **تحديث الحالة باستمرار:** حدّث هذه الخارطة وTD-52 وسجلات الأدلة ضمن نفس حزمة العمل، مع ذكر ما أُنجز فعليًا وما بقي وأسباب أي استثناء. لا تغيّر الحالة إلى مكتمل دون دليل قابل للتحقق.
8. **بوابة الإغلاق واضحة:** لا تُعلن إغلاق المرحلة السابعة إلا بعد حسم موانع الاعتماد، واستكمال أدلة التحقق المطلوبة، وإعداد حزمتي Central وBranch كلٌّ على حدة، وتسجيل موافقة المالك الصريحة على كل مخطط. لا يعتمد المنفّذ المخطط نيابة عن المالك.
9. **الانتقال المباشر بعد الإغلاق:** فور إغلاق المرحلة السابعة واعتماد المخططين، انتقل إلى المرحلة الثامنة لإجراء Entity Coverage واستكمال الكيانات الناقصة فقط، ثم المرحلتين 9 و10 لـ EF Core وMigrations. لا تبدأ API قبل اجتياز البوابات المحددة في هذه الخارطة.
10. **تواصل مختصر وعملي:** أعطِ المالك نتائج فعلية مختصرة (ما اكتمل، ما بقي، PR/CI)، لا رسائل تقدم شكلية ولا إعادة سرد للخطة في كل مرة. لا تطلب منه إعادة معلومات موجودة في المستودع أو هذه الخارطة. عند تعذر التنفيذ أو وجود اعتماد مطلوب، اذكر العائق المحدد بوضوح.
11. **لا ادعاء بعمل غير منفذ:** لا تقل إنك فحصت أو عدّلت أو اختبرت أو دمجت شيئًا إلا إذا نفّذت ذلك وتحققت من نتيجته في GitHub/CI أو بيئة التنفيذ.
12. **استئناف المحادثة الجديدة:** ابدأ بقراءة هذه الخارطة، وحالة PR المفتوح، وTD-52 وآخر سجل أدلة؛ اعتمد آخر حالة مؤكدة في المستودع لا ملخص محادثة قديم. تابع من المتبقي فقط، ولا تعِد الأعمال المكتملة.

**الأولوية الحالية:** تقليل زمن المرحلة السابعة بإغلاق المتبقي الحقيقي كحزمة واحدة، دون خفض مستوى الأدلة أو تجاوز موافقة المالك، ثم الانتقال مباشرة إلى Entity Coverage وEF Core وMigrations حسب الترتيب.


## قرار المالك — اعتماد أساس تصميم Offline Credential Verifier (2026-12-15)

اعتمد المالك مقترح `docs/technical-design/reviews/2026-12-13-offline-credential-verifier-threat-model-proposal.md` كأساس أمني للتصميم: اشتقاق Argon2id مستقل عن Central Identity، وحزمة تحقق موقعة ومشفرة ومقيدة بالفرع/الجهاز، ومفاتيح محمية منفصلة لكل نطاق ثقة، مع التدوير والاستعادة والاستجابة للاختراق وحد 24 ساعة وسلوك fail-closed عند تراجع الساعة. أي بديل بسبب FIPS يحتاج استثناءً موثقاً ومراجعة منفصلة. تبقى معاملات Argon2id الدقيقة، والخوارزميات/المكتبة، وتكامل OS keystore/TPM ومراسم استعادة المفاتيح خاضعة لمراجعة بيئة النشر.

هذا اعتماد لاتجاه التصميم فقط، وليس إذناً بالتنفيذ أو تفعيل Offline، ولا يضيف أعمدة/جداول أو يجيز نقل PasswordHash/SecurityStamp/tokens إلى Branch. تبقى اختبارات الأمن وRuntime وإثبات قدرات المنصة مطلوبة قبل إغلاق بوابة TD-32D. لا يتغير عدد Findings، ولا يبدأ EF Core أو DbContexts أو DDL أو Migrations قبل إغلاق المرحلة السابعة واعتماد Central وBranch.

- **تحديث F-41-02 — 2026-12-15 (PR #331):** نجحت اختبارات SQL Server 2025 الخاصة بعقد نشر Branch access snapshot: 111/111 Physical Schema، 42/42 Architecture، 2/2 Central SQL، 68/68 Central Domain، 178/178 Branch Domain، مع نجاح NuGet و.NET 10. الاختبارات تغطي rollback/concurrency/idempotency/session rebinding/revocation. الإجراء المخزن داخل الاختبار فقط؛ تكامل خدمة Application الإنتاجية يبقى مطلوباً لاحقاً. التفاصيل في `docs/evidence/phase-7-branch-access-snapshot-activation-evidence-2026-12-15.md`.


## تجميد نطاق المتبقي من المرحلة السابعة — 2026-12-15

هذا القسم هو القائمة الحصرية للأعمال المتبقية في المرحلة السابعة. لا تُنشأ مهام أو Findings أو PRs إضافية خارج هذه القائمة. أي ملاحظة جديدة تُسجل ضمن أحد البنود أدناه فقط، ولا تُعامل كنطاق جديد إلا إذا أثبتت تعارضاً مادياً يمنع اعتماد Central أو Branch.

### الأعمال المتبقية — حزمة إغلاق واحدة
1. **المراجعة النهائية صفاً بصف للجداول الفيزيائية الـ226 فقط:** استخدام الجرد TD-13 ومصفوفة العلاقات TD-14 والمصفوفة المرجعية الحالية ومصادر TD-32A..TD-32M وTD-12 للجداول المشتركة. لكل جدول يُتحقق من قاعدة/Schema ومكان الملكية، الأعمدة والأنواع والأطوال وNULL/default/precision/rowversion، PK وAlternate Keys، ترتيب ومطابقة FKs المركبة، الفهارس الفريدة والمركبة والمفلترة، CHECK predicates وتطابق TD-36/TD-37، Delete actions، ومصدر البيانات/هوية الإسقاط بين Central وBranch. تُسجل نتيجة كل جدول في سجل المطابقة القائم؛ لا تُنشأ جداول أو كيانات جديدة من عملية التدقيق.
2. **إغلاق التسوية العابرة للمخططات ضمن الملفات القائمة فقط:** إنهاء مراجعة TD-32I وTD-32J وTD-32K وTD-32L وTD-32M مقابل TD-13/TD-14 والقرارات المنطقية TD-22/TD-23 وTD-18، وحسم التعارضات الفعلية فقط. لا يُعاد فتح TD-32A..TD-32H أو أي قرار سابق إلا بدليل محدد يثبت تعارضاً.
3. **بوابة Offline Credential Verifier المحددة مسبقاً:** استكمال مراجعة ملاءمة بيئة النشر للخوارزمية والمكتبة، OS keystore/TPM، حيازة المفاتيح وتدويرها واستعادتها والاستجابة للاختراق، ثم اختبارات الأمن وRuntime المطلوبة. أساس التصميم معتمد؛ لا يُعاد فتح قرار التصميم ولا يُضاف تصميم بديل إلا إذا أثبتت بيئة النشر عدم إمكانية تطبيقه.
4. **إعداد حزمتَي الاعتماد النهائيتين:** تقرير Central مستقل وتقرير Branch مستقل، وكل منهما يبين الجداول والقرارات والأدلة والاستثناءات المتبقية. يُسجل اعتماد المالك الصريح لكل قاعدة على حدة؛ لا يوقع المنفذ أو الأتمتة نيابة عن المالك.

### ما لا يدخل في المتبقي من المرحلة السابعة
- Findings F-46-04 وF-47-04 وF-48-03 وF-51-04: بوابات Application/Worker مؤجلة لمراحل تنفيذها وفق تصنيف المالك؛ لا تُعاد كعوائق تصميم في المرحلة السابعة، ولا تُعلن مغلقة قبل أدلتها التنفيذية.
- لا يُعاد تنفيذ تدقيق المصدر/الأسماء الذي أثبت 228/228 في TD-13 وTD-14، وتصحيح 39 إحالة، وتوثيق استثناءات Identity الخمسة ومصادر جداول sync الأربعة، إلا عند ظهور دليل تناقض جديد.
- لا تُضاف جداول أو Entities أو قرارات أعمال أو تحسينات غير لازمة لإغلاق البنود الأربعة أعلاه.
- EF Core وDbContexts وConfigurations وDDL الإنتاجي وMigrations خارج المرحلة السابعة وممنوعة حتى اعتماد Central وBranch وإغلاق بوابة Entity Coverage في المرحلة الثامنة.

### معيار إغلاق المرحلة السابعة
تُغلق المرحلة فقط بعد اكتمال مراجعة الجداول الـ226 وتسجيل نتائجها، وحسم التسوية الفعلية لـ TD-32I..TD-32M، وإغلاق بوابة أمن Offline المطلوبة قبل التنفيذ/التفعيل، وإعداد تقريري Central وBranch، ثم تسجيل موافقة المالك الصريحة على كل تقرير. إذا لم يظهر تعارض، لا يُفتح أي نطاق إضافي. التنفيذ يكون في حزمة موحدة وPR واحد، مع إصلاح ملاحظات CI داخل PR نفسه.

**تعليمات الاستئناف:** على أي منفذ لاحق أن يتابع هذه القائمة حصراً، ويحدّث حالة البنود الأربعة نفسها في هذا الملف وTD-52. لا ينشئ قائمة متبقي جديدة ولا يقسمها إلى PRs متتابعة صغيرة.

## قرار المالك — بيئة تشغيل الخوادم (2026-12-15)

اختار المالك **Windows Server 2025** كنظام التشغيل المستهدف لخوادم Central والفروع. يُسجل القرار في TD-08 وTD-32D. لا يعني ذلك اختيار مزود استضافة أو مواصفات عتاد أو إصدار/ترخيص SQL Server. كما لا يُفترض توفر TPM 2.0؛ يجب إثبات توفره ودعم تمريره/إدارته على الخادم الفعلي قبل اعتماد تخزين مفاتيح Offline. تبقى مراجعة المكتبة والخوارزميات وحيازة المفاتيح وتدويرها واستعادتها واختبارات الأمن/Runtime مفتوحة، ويظل Offline verifier معطلاً إلى حين اجتيازها.

## توضيح تنفيذي للمتبقي — منع اعتبار التوثيق بديلاً عن التدقيق (2026-12-15)

حالة البنود الأربعة بعد آخر مراجعة موثقة:

| البند | المنجز المثبت | المتبقي الفعلي | الحالة |
|---|---|---|---|
| مراجعة 226 جدولاً | جرد الأسماء والمصادر 228/228؛ تصحيحات الإحالات السابقة؛ مراجعة محدودة لحدود الملكية والإسقاط في TD-32I..M | تدقيق حقول وعلاقات وقيود وفهارس كل جدول مع أدلة مصدر دقيقة؛ لا توجد حتى الآن نتيجة صف-بصف تثبت اكتمال ذلك | مفتوح |
| تسوية TD-32I..M | مراجعة اتساق محدودة للملكية وحدود Central/Branch والإسقاطات | استكمال مقارنة كل تعريف فيزيائي مقابل TD-13/TD-14 والمصدر المنطقي، وتسجيل أي تعارض حقيقي فقط | جزئي |
| Offline verifier | قرار Windows Server 2025 واتجاه التهديد/التصميم موثقان | تحديد مزود الاستضافة وطراز/نوع الخادم وبيانات TPM الفعلية؛ تثبيت مكتبة/معاملات التشفير وإجراءات المفاتيح؛ تنفيذ أدلة واختبارات البيئة الفعلية | مفتوح/محجوب ببيئة النشر |
| حزم الاعتماد | قالب ومتطلبات الاعتماد محددة في TD-52 | تقرير Central وتقرير Branch مدعومان بنتائج التدقيق، ثم موافقة المالك الصريحة لكل منهما | لم يبدأ الاعتماد |

### ترتيب التنفيذ الملزم للحزمة الواحدة
1. استخرج لكل جدول تعريفه الفيزيائي من TD-32A..TD-32M أو TD-12، ثم طابقه مع مصدره المنطقي وTD-13/TD-14. لا تستخدم البحث النصي التقريبي كدليل.
2. سجل لكل جدول: اسم الجدول وقاعدة البيانات وSchema والمالك؛ الأعمدة بالترتيب مع النوع والطول/الدقة وNULL/default/identity/computed/rowversion؛ PK وAlternate Keys؛ كل FK بأعمدة المصدر والهدف والترتيب وON DELETE؛ كل Index مع uniqueness/filter/key order/include؛ كل CHECK بنص predicate؛ ومصدر كل قرار. ضع رابط/مرجع القسم المحدد لكل عنصر.
3. صنّف النتيجة لكل جدول: Pass / Contradiction / Evidence Missing / Not Physical (للحالتين المستثناتين فقط). لا تستخدم Pass إذا غاب أي عنصر مطلوب أو كان المصدر غير حاسم.
4. عند وجود تناقض مثبت، أصلح المصدر المرجعي المعني ضمن نطاق المرحلة فقط، ثم أعد تدقيق الجدول المتأثر والاعتماديات المباشرة. لا تنشئ Finding أو كياناً جديداً إلا إذا كان التناقض يمنع الاعتماد فعلياً.
5. أنشئ حزمتين منفصلتين من السجل نفسه: Central وBranch. يجب أن تعرض كل حزمة قائمة جداولها ونتيجة كل جدول والأدلة والاستثناءات ومخاطر النشر. تبقى خانة موافقة المالك فارغة إلى أن يوافق صراحة.
6. بوابة Offline لا تُغلق بالوثائق النظرية: يلزم اختبار على Windows Server 2025 المستهدف أو بيئة مطابقة موثقة، مع إثبات TPM/key storage فعلياً. إذا لم تتوفر البيئة، يسجل ذلك كحاجز بيئي ولا يفعّل Offline.

لا يُسمح بتحديث حالة المرحلة السابعة إلى مكتملة أو بدء EF Core/DbContexts/Configurations/DDL/Migrations نتيجة استكمال هذا التوثيق وحده. هذا التوضيح لا يغير نطاق المرحلة المجمد ولا يضيف أعمالاً جديدة.


## قرار المالك — مكان إعدادات مفاتيح Offline verifier (2026-12-15)

طلب المالك وضع إعدادات مفاتيح Offline verifier في `appsettings.json`. يُعتمد ذلك للإعدادات غير السرية ومراجع المفاتيح فقط: KeyId/version، certificate thumbprint، Windows Certificate Store name/location، ومعرّفات الخوارزمية وملف المعاملات المعتمد والقيم التشغيلية غير السرية. تُحمى الملفات البيئية بصلاحيات Windows ACLs وتخضع لفحص الأسرار.

لا تُخزّن المفاتيح الخاصة أو مفاتيح التشفير الرئيسية أو كلمات المرور أو bytes سرية خام داخل `appsettings*.json` أو Git أو السجلات أو النسخ الاحتياطية العادية. يسترجع التطبيق المفتاح الخاص من Windows Certificate Store بهوية خدمة محدودة الصلاحيات؛ ويفضّل مفتاحاً غير قابل للتصدير ومحميّاً عتادياً إذا أثبت الخادم الفعلي دعم TPM/CNG. أي مفتاح مفقود أو غير قابل للوصول يؤدي إلى fail-closed دون fallback إلى ملف نصي أو مفتاح مضمن. تدوير المفاتيح وإلغاؤها واستعادتها والاستجابة للاختراق تتطلب إجراءات وحزمة أدلة مستقلة.

هذا القرار يحسم موضع الإعدادات غير السرية فقط، ولا يغلق بوابة Offline أو يجيز التنفيذ/التفعيل. تبقى أدلة الخادم الفعلي وTPM والمكتبة/المعاملات وإجراءات الحيازة والاستعادة واختبارات الأمن/Runtime مطلوبة وفق TD-32D وTD-52. لا يغيّر هذا القرار نطاق المرحلة السابعة أو عدد الجداول، ولا يسمح ببدء EF Core أو Migrations.


## قرار المالك — تجاوز المرحلة السابعة والانتقال إلى المرحلة الثامنة (2026-12-15)

قرر المالك تجاوز المرحلة السابعة بصفتها بوابة تنفيذ حالية، والانتقال مباشرة إلى المرحلة الثامنة (Domain Entity Coverage). هذا **استثناء صريح من ترتيب الخارطة** وليس إقراراً باكتمال المرحلة السابعة أو اعتماداً للمخطط الفيزيائي.

### أثر القرار وحدوده
- تسجل المرحلة السابعة: **متجاوزة بقرار المالك — غير مكتملة فنياً**. لا تغيّر نتائج التدقيق: حتى تاريخ هذا القرار لا يوجد في TD-52 دليل يثبت اكتمال التدقيق التفصيلي لأي من الجداول الـ226؛ وتبقى بوابة Offline deployment/security مفتوحة، كما لم تصدر موافقتا Central وBranch.
- تُحفظ جميع البنود غير المنجزة كديون/مخاطر موثقة، ولا تُحذف أو تُغلق أو يُعاد تصنيفها على أنها مكتملة. Offline verifier يبقى معطلاً.
- يبدأ العمل في المرحلة الثامنة على Domain Model الحالي ومصادر التصميم المعتمدة، مع تمييز أي استنتاج يعتمد على تفصيل فيزيائي غير مدقق بأنه **مؤقت/يحتاج تحققاً**. لا يُخترع Entity لمجرد وجود جدول، ولا يُعدّل قرار أعمال معتمد.
- لا يعني هذا القرار اعتماد Central أو Branch، ولا يجيز إنشاء EF Core Configurations أو DbContexts أو Production DDL أو Migrations. تبقى المرحلة التاسعة والعاشرة محجوبتين إلى أن تُحل المخاطر الفيزيائية ذات الصلة ويُعتمد المخططان، أو يصدر المالك قرار تجاوز مستقل ومحدد لهما بعد عرض المخاطر.
- يجب أن تتضمن مخرجات المرحلة الثامنة مصفوفة واضحة تربط كل تصنيف Entity/Child/Association/Value Object/Projection/Technical table بمصدره ودرجة الثقة، وتضع علامة Pending verification لأي قرار يعتمد على تفاصيل من المرحلة السابعة غير المحسومة.

### حالة المرحلة
- المرحلة 7: **Owner-skipped / Technically incomplete**.
- المرحلة 8: **مصرح ببدئها** وفق الحدود أعلاه.
- المرحلة 9 و10: **غير مصرح ببدئهما بهذا القرار**.

هذا القرار هو المرجع عند استئناف العمل في محادثة جديدة، ويمنع إعادة مطالبة المالك بتأكيد تجاوز المرحلة السابعة. لا يوسّع نطاق المشروع ولا يضيف كيانات أو جداول أو Findings جديدة.


## Phase 8 — Domain Entity Coverage execution record (2026-12-16)

The first repository-backed coverage pass is recorded in `docs/evidence/phase-8-domain-entity-coverage-2026-12-16.md`. It crosswalks all 228 TD-13 inventory entries (including the two excluded/deferred entries) against the current Central/Branch Domain source tree. TD-13/TD-52 identify 226 active physical inventory rows. The crosswalk found 33 name-based matches to existing concrete Domain types; this is navigation evidence only, not semantic completeness. It identifies 137 active business aggregate candidates without a matching type, while separately classifying technical, projection, association and snapshot/value-object rows.

**Phase 8 status: assessment recorded; NOT COMPLETE.** No entities were generated mechanically from table names. The remaining implementation must group missing concepts into justified Aggregate Roots and owned child entities, preserve Central/Branch authority, add invariant-focused Domain tests, and resolve every provisional classification. Existing type-name matches also require semantic review. Any dependence on unverified Phase 7 physical details stays Pending verification. EF Core, DbContexts, Configurations, production DDL and Migrations remain prohibited. The Phase 7 owner bypass remains a sequencing exception only; TD-52 evidence gaps are unchanged.

## Phase 8 — Domain implementation batch (2026-12-16)

PR #336 (`phase-8-domain-implementation-batch-2026-12-16`) adds a first coherent implementation batch: 26 Aggregate Roots across Central and Branch, their owned child entities/value records, and 23 focused unit-test files. The new roots are Branch, Employee, Supplier, PurchaseOrder, PurchaseRequest, ProductRequest, PriceVersion, Customer, OnlineOrder and Stocktake. Each new public Domain type includes an Arabic XML summary explaining its responsibility and ownership.

The implementation follows TD-15/16/17/18/22 and the approved DDD boundaries: Central owns supplier/purchase-order/product-request/pricing/customer/online-order/stocktake workflows; Branch originates PurchaseRequests; employee assignments allow multiple branches; product creation remains separate from ProductRequest approval; online order status remains independent of payment status; approved price/order snapshots are immutable; customer activation requires verification of the same normalized phone; stocktake counting starts only after complete Branch freeze evidence.

**Historical verification status:** This entry was written while PR #336 was open. PR #336 is now merged; its historical CI evidence remains as recorded in the implementation evidence. The current Phase 8 continuation is on `codex/phase-8-domain-coverage-completion`, uncommitted, and its final-head verification is pending. Phase 8 remains open.

**Coverage corrections:** the crosswalk records Central authority for `catalog.ProductCategories`, `Brands`, `Countries`, `Products` and `ProductUnits`, Branch authority for `inventory.Warehouses` and `WarehouseLocations`, and the owner-confirmed operational Aggregate Root boundary for Branch `inventory.InventoryBalances`. `InventoryMovements` remains the historical source of truth. See reconciled rows in the coverage evidence and TD-52 §22. This note is not a claim that all rows are closed.

**Still open in Phase 8:** all remaining TD-13 rows need semantic classification and source references; current matching types need invariant/field/lifecycle review; missing aggregates and child entities remain in Organization/Access, catalog extensions, Procurement receiving/invoices/returns, Promotions/Coupons, inventory transfers/quarantine/disposal/reorder, POS/Refunds, CRM/Loyalty, Fulfillment, Operations/Maintenance/Alerts/Audit. Domain tests must cover each implemented invariant and relevant transitions. Any conclusion depending on unaudited Phase 7 physical details remains Pending verification.

No EF Core, DbContexts, Infrastructure mappings, production DDL or Migrations were added. Phase 7 remains owner-skipped/technically incomplete; the bypass is not schema approval. Phases 9 and 10 remain blocked.



### Phase 8 implementation expansion — 2026-12-16

The same PR #336 now includes 20 Aggregate Roots: Branch, Employee, Role, Permission, Supplier, PurchaseOrder, PurchaseRequest, PurchaseReceipt, SupplierInvoice, SupplierReturn, ProductRequest, PriceVersion, Promotion, Customer, OnlineOrder, Stocktake, StockTransfer, Refund, PickingSession and DeliveryAttempt. Added owned records include PromotionCondition/Reward, receipt/invoice/return/refund lines and tender allocations, stock-transfer receipt installments/events, picking lines/scans, and delivery attempt facts.

The expanded batch also models Branch-originated ProductRequest separately from Central's review copy, Central CustomerComplaint assignment/action history, the Central LoyaltyAccount ledger with signed transactions, earn reversals, redemption restoration and lot expiry, plus RegisteredDevice, EmployeeSession and RuntimePolicy for Central access control. The batch now covers additional approved lifecycle boundaries: Central role/permission catalogues; typed promotion conditions/rewards and explicit approval/activation; Branch exceptional receipt approval before physical acceptance; Branch supplier invoice registration with exact original supplier invoice number; Central supplier return approval before Branch preparation/handover and settlement; Branch POS refunds paid only in cash with Central approval when an original electronic tender exists; Branch picking rejects mismatched/unknown barcode results without substituting products; Central stock transfer authorizes dispatch and each receipt installment, supports partial receipts, and prevents receiving above dispatched quantities; delivery remains one attempt in the first release.

Stable numeric codes for PurchaseRequest, PurchaseReceipt, SupplierInvoice, Promotion, Refund, Stocktake, Picking and StockTransfer are aligned to TD-34 registry values. Transient draft construction for PurchaseRequest and SupplierInvoice is not persisted as a synthetic status code; PurchaseReceipt Draft remains the approved value 1.

**Latest verification:** the CI run on commit `5dbe806` passed Release build/all tests and Architecture tests; SQL Server 2025 physical-schema tests were still running at the last check. Commits after that added SupplierReturn and DeliveryAttempt, so the current head still requires its own complete CI result. No merge is performed while current-head checks are pending.

Phase 8 remains open. See the evidence report for the full remaining domain list and the distinction between implemented roots and unimplemented modules.


### Phase 8 expansion — Customer, Loyalty and Branch ProductRequest

PR #336 now includes 23 Aggregate Roots and 20 focused test files. The additional CRM models are `CustomerComplaint` (Central assignments/actions) and `LoyaltyAccount` (Central ledger-derived balance, signed transactions, point lots, redeem allocations, expiry, EarnReversal and RedeemReversal). ProductRequest now has separate Branch-origin and Central-review Domain models, preserving the authority boundary. On `dae2431`, Release build/all tests passed (Central Domain 93, Branch Domain 189, Central SQL integration 2), Architecture tests passed, and the NuGet license audit passed; the separate SQL Server 2025 physical-schema job was still running. The complete final-head CI gate remains mandatory.

### Phase 8 continuation — 2026-12-16

The current working branch `codex/phase-8-domain-coverage-completion` extends the merged PR #336 batch with Branch access snapshot/session roots, Product attribute definitions and Product-owned values/media/barcodes/conversions/composite components, Employee permission history, and Supplier-owned product/return terms. The owner-confirmed boundaries and `InventoryBalance` operational root with `InventoryMovements` as the history source are recorded in TD-52 §22. See the updated implementation and coverage evidence for Arabic type summaries and remaining gaps.

**Verification on the current working tree at the time of this entry:** `dotnet build SupermarketSystem.sln -c Release` succeeded. The full Release test run passed Physical Schema SQL Server 2025 111/111, Central SQL integration 2/2, Central Domain 123/123, Branch Domain 200/200, and Architecture 43/43. Local SQL Server test setup is documented in `docs/evidence/phase-6-sqlserver-2025-evidence.md`; it uses the SQL Server 2025 Docker container on port 14333, keeps its password out of source/documentation, and the fixture creates/drops uniquely named test databases. New Product child collections are exposed through aggregate methods to keep this Phase 8 Domain change outside EF's current convention-based model until Phase 9. At that point Phase 8 remained open because 94 crosswalk rows were unresolved; the current follow-up reconciled Product availability, Stocktake, Customer verification/resolution, Carts and invoice attribute snapshots; 82 rows remain unresolved. No EF Core mappings, migrations, or Phase 9/10 work were added.

## Phase 8 closure and Phase 9 status — 2026-12-17

**Phase 8: complete.** The final coverage matrix records dispositions for all 228 TD-13 rows with zero Pending classifications. The Release build and four required checks on PR #337 passed; PR #337 was merged into `master` as `08fa96cf63178445933201740532bbdba98212dd`. See the [coverage report](../evidence/phase-8-domain-entity-coverage-2026-12-16.md) and [implementation evidence](../evidence/phase-8-domain-implementation-2026-12-16.md). This supersedes earlier interim Phase 8 status entries in this roadmap and TD-52 §21.

**Next: Phase 9 — EF Core Configurations and DbContexts. Status: blocked pending the Central/Branch Schema Approval Gate.** The TD-32I..TD-32M document-level reconciliation is complete (TD-52 §17). The remaining schema gate requires the 226-table field audit, separate Central and Branch schema packages, and the owner's explicit approval of both. Once closed, Phase 9 and Phase 10 may run locally with isolated SQL Server 2025 databases. Phase 7 remains Owner-skipped / Technically incomplete until the separate Production Security Readiness Gate is evidenced; Windows Server 2025/TPM and Offline verifier security are not prerequisites for local Phase 9/10 work. Offline verification remains disabled, and production DDL/deployment stays deferred until the owner requests production preparation.

**2026-12-18 schema-audit closure:** the 226-table field audit is complete at approved-definition/source level; column field registers cover all 226 tables and record the single resolved SupplierCode collation refinement. Separate Central and Branch packages cover 210 and 125 placements (109 shared), and the owner approved both for local Phase 9. See TD-52 §27 and the package registers under `docs/technical-design/approval-packages/`. **Phase 9 is now in progress locally.** Phase 10 migrations remain gated until Phase 9 verification and separate authorization; production deployment and Offline verifier work remain deferred.

**Phase 9 implementation update — 2026-12-18:** the existing Central Product Catalog mappings were aligned with the approved constraint names and `NO ACTION` delete behavior. The first Branch persistence slice now has `BranchDbContext` plus Warehouse and child WarehouseLocation mappings, including UUID v4 identity mapping, keys, indexes, rowversion, location type check, and UTC creation timestamp handling. This is a starting implementation slice, not Phase 9 completion: configurations and model-to-schema verification remain for the other implemented aggregates. No migrations or production DDL were created. `dotnet msbuild SupermarketSystem.sln -t:Build -p:Configuration=Release -nodeReuse:false -maxCpuCount:1 -v:minimal` succeeded; tests were not run in this update.

**PR #339 merged — 2026-12-18:** final-head GitHub build/test, Architecture, NuGet license, and SQL Server 2025 integration checks passed. The full local Release suite passed 502/502. The merge starts Phase 9 only. Remaining approved-entity configurations and model-to-schema verification continue on top of the merged `master`; Phase 10 remains separately gated.

**Phase 9 continuation — 2026-12-18:** Branch Infrastructure now also maps catalog projections, operational inventory records, purchase receipts, and receipt lines. InventoryBatch has the approved composite local FK to PurchaseReceiptLines. Central Brand now persists its approved optional bilingual description. The full Release solution build succeeded. All 112 Physical Schema SQL Server 2025 tests passed on a subsequent suite run; Central Domain 145, Branch Domain 204, Architecture 43, and Central SQL integration 2 tests passed in the full-solution run. That run had one SQL fixture cleanup timeout; its 9-test class passed on isolated rerun, followed by the full physical suite passing. Phase 9 remains in progress while other approved entities and full model-to-schema comparison remain unfinished. No migrations or production DDL were generated or applied.

**Services and Controllers:** Phase 11, after local Phases 9 and 10 pass. Build the repository and Unit of Work infrastructure, then the feature Application Service that coordinates the use case, then a thin API Controller that exposes the service over HTTP. Keep business invariants in Domain. The first slice is local and end-to-end tested.

**Phase 9 mapped-field comparison — 2026-12-20:** A new test compares mapped Central and Branch table columns, types and nullability with the approved registers. It passed after correcting rowversion nullability and accounting for separate Branch inventory authority and Central projection shapes. It does not cover unmapped tables or prove complete key/index/CHECK parity. Phase 9 remains open.

**Phase 9 catalog continuation — 2026-12-20.** Barcode, unit conversion, composite component and attribute-definition mappings now exist in Central and Branch. The SQL roundtrip test passed for barcode and conversion records. Product media requires an owner decision on the Domain deactivation timestamp absent from the approved physical schema. See TD-52 §32. Other mappings and full comparison remain pending.

**Product media decision — 2026-12-20.** The owner approved keeping the schema and using the business audit history for deactivation time. The audit schema supports the target and UTC time. Media mappings use the approved columns, and the later application workflow must append the audit entry with the change in one unit of work. Audit writing remains to be implemented. See TD-52 §33. Phase 9 remains open.

**Phase 9 execution plan.** See [the execution plan](PHASE-9-EXECUTION.md) for the counted baseline, work order and closure checks. Product attribute values are now mapped and tested through SQL Server roundtrip for all four types.

**Phase 9 Branch inventory continuation — 2026-12-21.** Branch now also maps `InventoryQuarantines`, `InventoryDisposalRequests`, `InventoryDisposalRequestLines`, `StockReservations` and `StockReservationAllocations` with the approved columns, keys, CHECK names and `NO ACTION` relationships. SQL Server 2025 tests create the five tables, verify twelve approved CHECK names, the reservation alternate key and thirteen local `NO ACTION` foreign keys, and roundtrip a quarantine with its disposal-request line plus an accepted reservation with its exact batch allocation. Explicit configurations now cover 24 of 210 Central and 29 of 125 Branch placements (53 of 335), leaving 282 unconfigured. The full Release build and the full local suite passed 514 tests (Central Domain 145, Branch Domain 204, Architecture 43, Central SQL 6, Physical Schema SQL 116). See TD-52 §37. No migration, production DDL or package was added; Phase 9 remains open.

**Phase 9 Branch stocktake lock — 2026-12-21.** Branch now maps `inventory.StocktakeLocks` with its eight approved columns, `PK_StocktakeLocks`, the `rowversion` token and the single local `NO ACTION` foreign key to the `catalog.Products` projection. No CHECK or unique index is approved for the table, and the Central stocktake identifiers plus `WarehouseLocationId` remain correlation GUIDs without foreign keys. The SQL Server 2025 test asserts the physical catalog, the create/release roundtrip with a changed `rowversion`, and rejection of an unknown product and of deleting a referenced product. Explicit configurations now cover 24 of 210 Central and 30 of 125 Branch placements (54 of 335), leaving 281 unconfigured. The full Release build and the full local suite passed 516 tests (Central Domain 145, Branch Domain 204, Architecture 43, Central SQL 6, Physical Schema SQL 118). See TD-52 §38. Four Branch inventory items still need an owner disposition before they can be mapped: the disposal execution Domain line references, the receipt line Domain product columns and its split register sections, the five-value Branch event enum against the approved `IN (1,2,3)` family, and the two policy tables that have no Domain type; `StocktakeFreezeAcknowledgements` waits on the Central `org.Branches` mapping. No migration, production DDL or package was added; Phase 9 remains open.

**Phase 9 Branch POS shift — 2026-12-21.** Branch now maps `sales.CashierShifts`, `sales.CashDrawerTransactions` and `sales.CashDrawerReconciliations` under `Pos/Shifts/Persistence` with the approved TD-20 §3.1–3.3 columns: UUID v4 primary keys, `datetime2(3)` timestamps, `decimal(18,3)` amounts, `rowversion` tokens on the shift and the reconciliation, the approved `CK_CashierShifts_ShiftStatus_Code` and `CK_CashDrawerTransactions_TransactionType_Code` CHECK names, the filtered unique `UX_CashierShifts_CashierEmployeeId` on `ShiftStatus = 1` with the two approved supporting indexes, `UX_CashDrawerReconciliations_CashierShiftId`, and the two local `NO ACTION` foreign keys from the drawer rows to their shift. The SQL Server 2025 test asserts the physical catalog of the three tables, the approved key, CHECK and index names, an open → cash-in → close lifecycle roundtrip with a `-5` reconciliation and a changed `rowversion`, and SQL rejection of a duplicate active shift, invalid status codes, a duplicate reconciliation and deleting a referenced shift. Explicit configurations now cover 24 of 210 Central and 33 of 125 Branch placements (57 of 335), leaving 278 unconfigured. The full Release build and the full local suite passed 518 tests (Central Domain 145, Branch Domain 204, Architecture 43, Central SQL 6, Physical Schema SQL 120). See TD-52 §39. The Branch inventory disposition items from the previous entry remain pending with their owner. No migration, production DDL or package was added; Phase 9 remains open.

**Phase 9 Branch POS suspended sales — 2026-12-22.** Branch now maps `sales.SuspendedSales` and `sales.SuspendedSaleLines` under `Pos/Sales/Persistence` with the approved TD-20 §4 columns: UUID v4 primary keys, `datetime2(3)` timestamps, `decimal(18,3)` quantity and last-displayed price, a `rowversion` token on the suspended sale, the approved `CK_SuspendedSales_SuspendedStatus_Code` (`IN (1,2,3)`), and the two local `NO ACTION` foreign keys from the suspended sale to `CashierShifts` and from its lines to `SuspendedSales`. The Domain read-only `Lines` collection is wired to its backing field and the informational `LastDisplayedUnitPrice` stays a nullable snapshot. The SQL Server 2025 test asserts the physical catalog of both tables, the approved key/CHECK/FK names, a create → add-line → resume lifecycle roundtrip with a changed `rowversion`, and SQL rejection of an invalid status code and deleting a referenced shift or sale. Explicit configurations now cover 24 of 210 Central and 35 of 125 Branch placements (59 of 335), leaving 276 unconfigured. The full Release build and the full local suite passed 520 tests (Central Domain 145, Branch Domain 204, Architecture 43, Central SQL 6, Physical Schema SQL 122). See TD-52 §40. The Branch inventory disposition items remain pending with their owner. No migration, production DDL or package was added; Phase 9 remains open.

**Phase 9 Branch POS invoices — 2026-12-22.** Branch now maps `sales.InvoiceSequences`, `sales.SalesInvoices`, `sales.SalesInvoiceLines`, `sales.SalesInvoiceLineAttributeSnapshots`, `sales.SalesInvoiceDiscounts`, `sales.SalesInvoiceDiscountLineAllocations`, `sales.SalesInvoiceBatchIssues`, `sales.CompositeSaleComponentIssues`, `sales.InvoicePrintRecords` and `sales.InvoiceCancellationRequests` under `Pos/Sales/Persistence` with the approved TD-20 §5–6 and TD-32G columns, keys, eighteen CHECK names, seven unique indexes, four alternate keys and fifteen local `NO ACTION` foreign keys. `sales.SalePaymentAllocations` is mapped with its approved columns, status CHECK and invoice FK, while its two required payment foreign keys wait for the Branch payments slice. The SQL Server 2025 tests assert the eleven-table physical catalog, a full draft → completion → print → cancellation-request roundtrip and SQL rejection of invalid checks, a duplicate invoice number and deleting referenced rows. Explicit configurations now cover 24 of 210 Central and 45 of 125 Branch placements (69 of 335), leaving 266 unconfigured. The full Release build and the full local suite passed 522 tests (Central Domain 145, Branch Domain 204, Architecture 43, Central SQL 6, Physical Schema SQL 124). See TD-52 §41. The Branch inventory disposition items remain pending with their owner. No migration, production DDL or package was added; Phase 9 remains open.

**Phase 9 Branch payments — 2026-12-22.** Branch now maps `payments.PaymentMethods` and `payments.PaymentTransactions` under `Payments/.../Persistence` with the approved register columns, the two method CHECK names and unique method code, the four transaction CHECK names and unique idempotency key, and the two local `NO ACTION` FKs to `PaymentMethods` and `SalesInvoices`. `sales.SalePaymentAllocations` now carries all three required local FKs, completing the invoice allocation contract. `payments.PaymentTransactions` maps the approved nullable `BranchId` as a shadow persistence property and ignores the Domain-only `CashierShiftId`/`POSDeviceId` and non-nullable Domain `BranchId` mismatch; owner disposition remains open. `payments.Refunds` and dependants remain blocked by the register rows that merge excluded `RefundAttempts` columns. SQL Server 2025 tests assert the physical catalog, roundtrip and constraint rejection. Explicit configurations now cover 24 of 210 Central and 48 of 125 Branch placements (72 of 335), leaving 263 unconfigured. The full Release build and full local suite passed 524 tests (Central Domain 145, Branch Domain 204, Architecture 43, Central SQL 6, Physical Schema SQL 126). See TD-52 §42. No migration, production DDL or package was added; Phase 9 remains open.

**Phase 9 Branch fulfillment execution - 2026-12-22.** Branch now maps `fulfillment.FulfillmentTasks`, `fulfillment.FulfillmentExceptions`, `fulfillment.PickingSessions`, `fulfillment.PickingLines`, `fulfillment.PickingLineScans`, `fulfillment.DeliveryAssignments`, `fulfillment.DeliveryAttempts`, `fulfillment.PickupHandovers`, `fulfillment.FailedDeliveryReturns`, `fulfillment.FailedDeliveryReturnLines` and `fulfillment.DeliveryReturnInspections` under `Pos/Fulfillment/Persistence` with the approved TD-22 §9–11 and TD-32I columns, seventeen CHECK names, eight unique indexes, six approved supporting indexes (plus two EF FK-convention indexes on the optional inspection FKs), and seven local `NO ACTION` foreign keys. `FulfillmentTasks`, `FulfillmentExceptions`, `DeliveryAssignments` and `PickupHandovers` use Infrastructure projections; the remaining seven tables map the existing Domain types, with `DeliveryReturnInspection.InspectedQuantity` and `FailedDeliveryReturn.Inspections` ignored and the inspection `Notes`/inventory references mapped as shadows to match the approved columns. SQL Server 2025 tests assert the physical catalog, a full picking/exception/assignment/handover/delivery-return-inspection roundtrip and SQL rejection of invalid checks, duplicates, unknown FKs and referenced-row deletion. The Branch returns/exchange tables remain blocked pending owner disposition due the nullable approved `SalesReturnLines.OriginalSalesInvoiceLineId` versus non-nullable Domain property and EF Core's inability to include a nullable shadow property in the required alternate key/ composite FK, plus Domain-only return fields; the refunds and inventory blockers remain pending. Explicit configurations now cover 24 of 210 Central and 59 of 125 Branch placements (83 of 335), leaving 252 unconfigured. The full Release build and full local suite passed 526 tests (Central Domain 145, Branch Domain 204, Architecture 43, Central SQL 6, Physical Schema SQL 128). See TD-52 §43. No migration, production DDL or package was added; Phase 9 remains open.

**Phase 9 Branch audit, alert and durable-sync mappings - 2026-12-22.** Branch now maps `alerts.AlertEvents`, `audit.AuditEntries`, `audit.AuditChangeDetails` and `audit.SecurityEvents` under `Alerts/Persistence` and `Audit/Persistence`, plus `sync.OutboxMessages`, `sync.InboxMessages`, `sync.ProcessedOperations` and `sync.SyncCheckpoints` under `Sync/Persistence`, all through Infrastructure projections using the approved register columns, PK names, CHECK names, unique/filtered indexes, the local `NO ACTION` AuditChangeDetails → AuditEntries FK and local correlation-only identity columns. SQL Server 2025 tests assert the physical catalog, index filters/includes, roundtrip of local audit/alert/security/sync rows, and SQL rejection of invalid checks, duplicate keys, unknown audit FK references and referenced-row deletion. Explicit configurations now cover 24 of 210 Central and 67 of 125 Branch placements (91 of 335), leaving 244 unconfigured. The full Release build and full local suite passed 530 tests (Central Domain 145, Branch Domain 204, Architecture 43, Central SQL 6, Physical Schema SQL 132). See TD-52 §44. No migration, production DDL or package was added; Phase 9 remains open.

**Phase 9 Branch maintenance mappings - 2026-12-22.** Branch now maps `maintenance.MaintainableAssets`, `maintenance.MaintenanceRequests` and `maintenance.MaintenanceDocuments` under `Operations/Maintenance/Persistence` through Infrastructure projections using the approved TD-23 §6 and TD-32J §3/§10/§12/§13.2 contracts: four approved CHECK names, `UX_MaintainableAssets_BranchId_AssetCode`, the F-50-02 alternate key `AK_MaintainableAssets_BranchId_MaintainableAssetId` (repository convention for the unnamed approved key), the single and composite optional local `NO ACTION` asset FKs on `MaintenanceRequests`, and the local `DocumentType`-unchecked document FK to `MaintenanceRequests`. SQL Server 2025 tests assert the physical catalog, rowversion change, roundtrip including an unregistered-asset request and document metadata, and SQL rejection of invalid checks, duplicate asset code, wrong-Branch asset tuple, unknown asset/request and referenced-row deletion. `maintenance.MaintenanceWorkLogs` remains blocked pending an owner/register disposition because the Branch register unions the 14 TD-23 full-table rows with the 8 TD-32J §14.1 Branch-projection rows, so the field-parity gate expects the six Central-only technician columns. Explicit configurations now cover 24 of 210 Central and 70 of 125 Branch placements (94 of 335), leaving 241 unconfigured. The full Release build and full local suite passed 532 tests (Central Domain 145, Branch Domain 204, Architecture 43, Central SQL 6, Physical Schema SQL 134). See TD-52 §45. No migration, production DDL or package was added; Phase 9 remains open.

**Phase 9 Branch CRM projection mappings - 2026-12-24.** Branch now maps `crm.Customers`, `crm.LoyaltyAccounts` and `crm.LoyaltyPointTransactions` under `Crm/Persistence` through Infrastructure projections (no Branch Domain CRM or loyalty types exist), using the approved TD-22 §2.1/§7.2/§7.3, TD-32I §4/§15 and Branch register contracts: eleven, six and twelve approved columns, UUID v4 keys without database generation, `datetime2(3)` timestamps, `decimal(18,3)` points values, `bigint` rule version, `rowversion` on all three tables, `PK_Customers`/`PK_LoyaltyAccounts`/`PK_LoyaltyPointTransactions`, the three Branch-scoped CHECK names (`CK_LoyaltyAccounts_AccountStatus_Code`, `CK_LoyaltyPointTransactions_TransactionType_Code`, `CK_LoyaltyPointTransactions_SourceType_Code`), no Branch `CK_Customers_CustomerStatus_Code` (Central-only in TD-37), the five unique projection/idempotency indexes required by TD-32I §4/§7.2 (`UserId`, `CustomerNumber`, `NormalizedPhone`, `CustomerId`, `OperationId`, EF convention names because the approved specification names none), and zero foreign keys because TD-32I §8.1/§8.3 enumerate Central-only CRM relationships, §8.5 keeps Branch customer/account identifiers as correlations and Branch has no local `auth.Users`/loyalty authority. Because EF Core conventions cannot address the approved non-default `crm` schema, the configuration introduces exactly three explicit `ToTable` literals (`Customers`, `LoyaltyAccounts`, `LoyaltyPointTransactions`); the repository owner approved that baseline increase under the AGENTS.md §5 rule with the physical-schema rationale recorded in the PR, the three rows were added to `tests/Architecture.Tests/ef-core-explicit-name-mappings.baseline` for `CrmConfigurations.cs` only, and the new `EF_Core_configurations_must_not_introduce_new_explicit_table_or_column_name_literals` test passes. SQL Server 2025 tests assert the physical catalog against the Branch register, the primary-key/CHECK/unique-index names, the deliberate absence of the Central-only status CHECK, a customer/loyalty-account/point-transaction roundtrip with null optional fields and a `rowversion` change, and SQL rejection of invalid status/type/source codes (547) and duplicate customer number/phone/user id/customer id/operation id (2601). Explicit configurations now cover 24 of 210 Central and 73 of 125 Branch placements (97 of 335), leaving 238 unconfigured. The full Release build and full local suite passed 535 tests (Central Domain 145, Branch Domain 204, Architecture 44, Central SQL 6, Physical Schema SQL 136). See TD-52 §46. No migration, production DDL or package was added; Phase 9 remains open.

**Phase 9 Branch assigned-order projection mappings - 2026-12-24.** Branch now maps `online.Orders`, `online.OrderLines`, `online.OrderReservations` and `online.OrderDeliveryDetails` under `Online/Persistence` through Infrastructure projections (no Branch Domain online-order types exist), using the approved TD-22 §3.2/§4.1/§4.2, TD-32I §3.1/§4/§8.1/§8.5/§15, TD-14 and Branch register contracts: sixteen, twelve, ten and nine approved columns, UUID v4 keys without database generation, `datetime2(3)` timestamps, `decimal(18,3)` amounts, `char(3)` currency, `rowversion` on all four tables, `PK_Orders`/`PK_OrderLines`/`PK_OrderReservations`/`PK_OrderDeliveryDetails`, the three Branch-scoped order CHECK names (`CK_Orders_SourceType_Code`, `CK_Orders_FulfillmentType_Code`, `CK_Orders_OrderStatus_Code`), no Branch copy of the two Central-only `OrderReservations` code CHECKs, the four approved alternate keys (`AK_Orders_Order_Branch`, `AK_Orders_Order_Customer`, `AK_OrderLines_Order_Line`, `AK_OrderReservations_Reservation_Order`), the unique `OrderNumber`/`OrderId`/`OperationId` indexes and the three approved supporting indexes (EF convention names because the approved specification names none), and zero foreign keys because TD-32I §8.1/§8.4 keep customer/branch/child FKs Central-local and §8.5 keeps Branch-side order identifiers as correlations. Because EF Core conventions cannot address the approved non-default `online` schema, the configuration introduces exactly four explicit `ToTable` literals (`Orders`, `OrderLines`, `OrderReservations`, `OrderDeliveryDetails`); the repository owner approved that baseline increase under the AGENTS.md §5 rule with the physical-schema rationale recorded in the PR, the four rows were added to `tests/Architecture.Tests/ef-core-explicit-name-mappings.baseline` for `Online/Persistence/OnlineConfigurations.cs` only, and `EF_Core_configurations_must_not_introduce_new_explicit_table_or_column_name_literals` passes. SQL Server 2025 tests assert the physical catalog against the Branch register, the PK/CHECK/AK/unique-index/supporting-index names, zero foreign keys, an order → lines → reservation → delivery-detail roundtrip with a changed `rowversion`, SQL rejection of invalid source/fulfillment/status codes (547) and duplicate order number, per-order reservation, operation id and per-order delivery detail (2601), and the deliberate absence of the customer FK and the Central-only reservation CHECKs. Explicit configurations now cover 24 of 210 Central and 77 of 125 Branch placements (101 of 335), leaving 234 unconfigured. The full Release build and full local suite passed 537 tests (Central Domain 145, Branch Domain 204, Architecture 44, Central SQL 6, Physical Schema SQL 138). See TD-52 §47. No migration, production DDL or package was added; Phase 9 remains open.
