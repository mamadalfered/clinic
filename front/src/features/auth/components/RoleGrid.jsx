import { useTranslation } from 'react-i18next';
import { QueryState } from '@/shared/ui/QueryState';
import { ROLE_ICONS, roleCopy } from '@/features/auth/constants';

const RoleSkeleton = () => (
  <div className="grid grid-cols-2 gap-3">
    {Array.from({ length: 6 }).map((_, index) => (
      <div key={index} className="skeleton h-28 rounded-2xl" />
    ))}
  </div>
);

/** شبکهٔ انتخاب نقش — داده از هوک صفحه می‌آید، این‌جا فقط نمایش/تعامل. */
export const RoleGrid = ({ query, roles, selected, onSelect }) => {
  const { t } = useTranslation('auth');
  const copy = roleCopy(t);

  return (
    <QueryState
      isPending={query.isPending}
      isError={query.isError}
      error={query.error}
      isEmpty={!query.isPending && roles.length === 0}
      skeleton={<RoleSkeleton />}
      emptyTitle={t('profile.emptyTitle')}
      emptyDescription={t('profile.emptyDescription')}
      onRetry={query.refetch}
    >
      {() => (
        <div id="roleGrid" className="grid grid-cols-2 gap-3">
          {roles.map((role) => {
            const isSelected = selected === role.key;
            const localized = copy[role.key] ?? role;

            return (
              <button
                key={role.key}
                type="button"
                onClick={() => onSelect(role.key)}
                aria-pressed={isSelected}
                className={`role-card flex flex-col items-center justify-center gap-2 p-4 rounded-2xl bg-surface-container-lowest border-2 transition-all text-center ${
                  isSelected
                    ? 'border-primary bg-primary/5'
                    : 'border-outline-variant/30 hover:border-primary/40'
                }`}
              >
                <span className="material-symbols-outlined text-[28px] text-on-surface-variant">
                  {ROLE_ICONS[role.key] ?? 'person'}
                </span>
                <span className="text-body-sm font-semibold text-on-surface">{localized.label}</span>
                <span className="text-label-sm text-outline">{localized.description ?? role.description}</span>
              </button>
            );
          })}
        </div>
      )}
    </QueryState>
  );
};
