# الگوهای آماده (فرانت)

## ۱) سرویس

```js
import { api } from '@/core/api/http';

export const notesApi = {
  list: (params) => api.get('/notes', { params }),
  get: (id) => api.get(`/notes/${id}`),
  create: (payload) => api.post('/notes', payload),
  update: (id, payload) => api.put(`/notes/${id}`, payload),
  remove: (id) => api.delete(`/notes/${id}`),
};
```

## ۲) Query Key

در `config/env.js`:

```js
notes: {
  all: ['notes'],
  list: (params) => ['notes', 'list', params],
  detail: (id) => ['notes', 'detail', id],
},
```

## ۳) Hook

```js
export const useNotes = (params) =>
  useQuery({
    queryKey: QUERY_KEYS.notes.list(params),
    queryFn: () => notesApi.list(params),
    placeholderData: keepPreviousData,
  });

export const useCreateNote = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: notesApi.create,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: QUERY_KEYS.notes.all });
      toast.success('یادداشت ایجاد شد.');
    },
  });
};
```

## ۴) Schema

```js
export const noteSchema = z.object({
  title: z.string().trim().min(3, 'عنوان حداقل ۳ کاراکتر است.').max(200, 'حداکثر ۲۰۰ کاراکتر.'),
  body: z.string().trim().max(4000, 'حداکثر ۴۰۰۰ کاراکتر.').optional(),
});
```

## ۵) صفحهٔ فهرست

```jsx
const NotesPage = () => {
  const [searchParams, setSearchParams] = useSearchParams();
  const page = Math.max(1, Number(searchParams.get('page') || 1));
  const { data, isLoading, isError, error, refetch } = useNotes({ page, pageSize: 10 });

  return (
    <>
      <PageHeader title="یادداشت‌ها" actions={<Can permission={PERMISSIONS.NOTES_CREATE}><Button>یادداشت جدید</Button></Can>} />
      <Card>
        {isError ? (
          <ErrorState message={error?.message} onRetry={refetch} />
        ) : (
          <DataTable
            columns={columns}
            rows={data?.items ?? []}
            loading={isLoading}
            empty={<EmptyState title="یادداشتی نیست" />}
          />
        )}
        <Pagination page={page} totalPages={data?.totalPages ?? 1} totalCount={data?.totalCount} pageSize={10}
          onChange={(next) => setSearchParams({ page: String(next) })} />
      </Card>
    </>
  );
};
```

## ۶) فرم

```jsx
const { register, handleSubmit, formState: { errors } } = useZodForm({
  schema: noteSchema,
  defaultValues: { title: '', body: '' },
});

const onSubmit = handleSubmit(async (values) => {
  try {
    await createNote.mutateAsync(values);
    navigate('/notes');
  } catch (error) {
    setServerErrors(getValidationErrors(error));
    if (error?.status !== 400) notifyError(error);
  }
});
```

## ۷) مسیر

```jsx
// فاز UI: بدون گارد (دروازهٔ ورود خاموش است)
<Route path="notes" element={<NotesPage />} />

// فاز API: با گارد مجوز
<Route
  path="notes"
  element={
    <RequirePermission permission={PERMISSIONS.NOTES_READ}>
      <NotesPage />
    </RequirePermission>
  }
/>
```

## ۸) منو

آیتم منوی سایت در `app/navigation/siteNav.js` (داخل `SITE_CATEGORIES`) و آیتم
سایدبار پنل در `app/navigation/panelSidebars.js` اضافه می‌شود:

```js
// siteNav.js — یک آیتم داخل دستهٔ «پشتیبانی»
{ href: '/notes', icon: 'sticky_note_2', label: 'یادداشت‌ها' }

// panelSidebars.js — گروه اختصاصی پنل
{ href: '/company/notes', icon: 'sticky_note_2', label: 'یادداشت‌ها' }
```

## ۹) مجوز

1. `PermissionKeys.cs` (بک‌اند) + `RolePermissions`.
2. `front/src/core/access/permissions.js`.
3. `npm run check:permissions`.
4. `[Authorize(Policy = "Perm:notes.read")]` در کنترلر.
