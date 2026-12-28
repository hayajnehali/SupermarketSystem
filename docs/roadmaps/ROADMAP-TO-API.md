# خارطة بناء SupermarketSystem حتى الإطلاق المحلي

## الحالة الحالية

PR #343 مدمج. أزيلت إعدادات EF Core ومشاريع الاختبار القديمة بناءً على توجيه المالك؛ لم تُنشأ migrations. Domain وطبقات التطبيق والاستضافة الحالية هي نقطة الانطلاق، وتُراجع حالتها من الفرع المزامن مع `master` قبل تنفيذ كل شريحة.

## أسلوب التنفيذ

نبني Vertical Slices مكتملة. لا نؤجل الخدمات والـControllers إلى ما بعد إنهاء كل persistence، ولا نبني الواجهة منفصلة عن API. لكل شريحة ننجز Domain المعتمد، EF Core persistence وفق TD-54، Application Service، API endpoint، ثم واجهة المستخدم والتدفق المتصل.

## مشاركة الكود بين Central وBranch

- `Supermarket.Domain.Shared` هو المصدر المشترك لـ`EntityBase` و`AggregateRoot`؛ يستخدمهما Central.Domain وBranch.Domain دون نسخ محلي.
- أي تنفيذ تقني متماثل بين المضيفين يوضع مرة واحدة في مشروع مشترك مناسب لطبقته. لا يوضع ASP.NET أو Infrastructure داخل Domain.Shared أو BuildingBlocks لأن Domain يعتمد على BuildingBlocks.
- دمج تنفيذي `HttpCurrentActor` المتطابقين في مشروع `Supermarket.Infrastructure.Shared` مشترك، مع إبقاء عقد `ICurrentActor` في BuildingBlocks وربط التنفيذ المشترك في Central وBranch.

## ترتيب الإنجاز

1. **تثبيت الأساس:** مزامنة الفرع مع `master`، ومراجعة الحالة الحالية للحلول وDbContexts وحدود Central/Branch.
2. **إزالة التكرار المشترك:** إبقاء EntityBase/AggregateRoot في Domain.Shared، ودمج HttpCurrentActor في Supermarket.Infrastructure.Shared ثم ربطه بالمضيفين.
3. **الكتالوج:** استكمال شريحة Product Catalog من Domain إلى persistence وService وAPI ثم شاشات المنتجات والتصنيفات والوحدات.
4. **هوية موظفي المركز:** الدخول والجلسات (TD-56) وإدارة الفروع والموظفين والأدوار (TD-58) منفذة في backend. تبقى الواجهة. لا يوجد سجل تدقيق بقرار المالك.
   رسائل الـAPI الحالية متاحة بالعربية والإنجليزية حسب TD-57، وكل شريحة جديدة تضيف رسائلها باللغتين.
5. **التوريد والمخزون:** إدارة الموردين (TD-59) وأوامر الشراء (TD-60) منفذة في backend. الباقي: طلبات الفروع والاستلام والفواتير والمرتجعات، وتحتاج Branch Inventory، مع إكمال تدفقات الاستلام والحركات والأرصدة.
6. **البيع:** Pricing/Promotions ثم POS/Sales/Payments/Returns، مع إكمال كل endpoint وشاشة مرتبطة بالشريحة.
7. **القنوات والعملاء:** Online/Fulfillment ثم CRM/Loyalty، ثم Operations/Audit/Sync حسب اعتماد الميزات واحتياجاتها.
8. **اكتمال الكود:** إنهاء الخدمات والـControllers والواجهة لكل الميزات المعتمدة، والتحقق من Release build. لا تُعلن ميزة مكتملة إذا كان تدفقها ينتهي عند طبقة دون الطبقات التالية.
9. **مرحلة الاختبارات:** بعد اكتمال نطاق الكود، تُستعاد مشاريع الاختبار بطلب المالك، وتُنفذ اختبارات Domain وAPI والتكامل على SQL Server معزول. يُذكر بوضوح أن الاختبارات غير موجودة حتى استعادتها فعلياً.
10. **Migrations:** التحقق من EF models أولاً، ثم إنشاء migrations ومراجعة SQL المولّد، وتشغيل اختبارات قاعدة البيانات، وبعدها موافقة المالك قبل التطبيق. لا نشر أو تجربة Production ضمن هذه الخطة.

## قواعد ثابتة

- Domain والعلاقات المعتمدة مصدر نموذج persistence؛ EF Core/provider conventions هي الخيار الافتراضي وفق TD-54.
- الحفاظ على Clean Architecture وCentral/Branch، واستخدام Repositories وUnit of Work ضمن الحدود المعتمدة.
- لا handwritten SQL، ولا CQRS، ولا إعدادات أو abstractions لا تحتاجها الشريحة.
- الحفاظ على العلاقات والقيود والتزامن والدقة المطلوبة، وعدم إنشاء shadow properties دون قرار معتمد.
- لا تُضاف حزم أو مشاريع اختبار أو migrations خارج النطاق الموافق عليه.
- PR واحد مفتوح كحد أقصى؛ لا دمج دون تفويض المالك ونجاح الفحوص المطلوبة.

## نقطة البدء التالية

ابدأ بتثبيت الفرع على آخر `master` ثم نفّذ شريحة Product Catalog كاملة كأول Vertical Slice. بعد مراجعة نجاحها، تابع ترتيب الميزات أعلاه دون إعادة فتح القرارات المعتمدة.
