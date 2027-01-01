# المرحلة التاسعة — شرائح backend وfrontend المتكاملة

> ترتيب المراحل وحالتها في [خطة تنفيذ المشروع](PROJECT-EXECUTION-PLAN.md).

## الهدف

إكمال التطبيق على شكل Vertical Slices من Domain حتى واجهة المستخدم، مع إعادة بناء persistence وفق TD-54. لا تُعد هذه المرحلة مجرد إضافة EF configurations؛ تشمل Application Services وAPI Controllers والواجهة الخاصة بكل ميزة.

## التنفيذ

1. مزامنة الفرع مع آخر `master` ومراجعة Domain وDbContexts والطبقات الموجودة.
2. تثبيت المشاركة الصحيحة بين المضيفين: يستخدم الاثنان `EntityBase` و`AggregateRoot` من Domain.Shared؛ يُنقل تنفيذ `HttpCurrentActor` المتطابق إلى `Supermarket.Infrastructure.Shared`، مع بقاء عقد `ICurrentActor` في BuildingBlocks وربط التنفيذ المشترك في DI للمضيفين.
3. إكمال Product Catalog: EF model conventions، تحقق النموذج، Repository وUnit of Work عند الحاجة، Service، API، ثم واجهات الكتالوج.
4. تكرار النمط بالترتيب: Identity (TD-56) → Procurement → ربط الفرع بالمركز ودخوله (TD-61) → Inventory → Pricing/Promotions → POS/Payments/Returns → Online/Fulfillment → CRM/Loyalty → Operations/Audit/Sync.
5. إكمال كل تدفق عبر Central/Branch والواجهة قبل اعتباره منجزاً، مع الحفاظ على حدود الملكية والتجميع وقواعد Domain.
6. بعد اكتمال نطاق الكود، استعادة الاختبارات بطلب المالك وتشغيلها، بما فيها تكامل SQL Server مع قاعدة اختبار معزولة.
7. بعد التحقق من النماذج، إنشاء migrations ومراجعة SQL المولّد واختبارها؛ لا تُطبق إلا بموافقة المالك.

## شروط الإغلاق

- كل ميزة معتمدة لها Service وAPI والواجهة المطلوبة، ولا توجد تدفقات ناقصة بين الطبقات.
- Central وBranch منفصلان، واتجاه الاعتماديات مطابق لـClean Architecture.
- EntityBase/AggregateRoot مشتركان دون نسخ، وHttpCurrentActor له تنفيذ واحد مشترك دون تسريب ASP.NET إلى Domain.Shared أو BuildingBlocks.
- EF models متحققة وفق TD-54، مع الحفاظ على العلاقات والنزاهة والتزامن والدقة دون إعدادات غير لازمة أو shadow properties غير معتمدة.
- Release build ناجح. نتائج الاختبارات تُذكر فقط بعد استعادة مشاريعها وتشغيلها فعلياً.
- مراجعة SQL المولّد واختبارات SQL Server المعزول ناجحة قبل طلب موافقة تطبيق migrations.

## الوضع الحالي

المرحلة غير مكتملة. أزيلت EF configurations ومشاريع الاختبار السابقة بطلب المالك، لذا تبدأ الشريحة التالية من الحالة الحالية في Domain والبنية الموجودة، ولا تفترض وجود persistence أو تغطية اختبارية من الملفات المحذوفة. backend شريحة Product Catalog وهوية موظفي المركز وإدارتهم (TD-56 وTD-58) وإدارة الموردين (TD-59) وأوامر الشراء (TD-60) منفذة ومجرّبة على قاعدة LocalDB مؤقتة، دون migrations أو واجهة. الخطة العامة وترتيب الميزات في [خارطة الطريق](ROADMAP-TO-API.md).
