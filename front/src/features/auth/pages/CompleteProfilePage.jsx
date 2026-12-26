/* صفحهٔ «تکمیل پروفایل» — برگردان پروتوتایپ HTML (complete-profile.html)، مسیر: /complete-profile
   نقش‌ها از useRoleOptions، اعتبارسنجی از schemas و شبکهٔ نقش از components. */
import { useState } from 'react';
import { Trans, useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';
import { RoleGrid } from '@/features/auth/components/RoleGrid';
import { useCompleteProfile, useRoleOptions } from '@/features/auth/hooks/useAuthFlows';
import { createProfileStepSchema, firstIssue } from '@/features/auth/schemas/authSchemas';

const CompleteProfilePage = () => {
  const { t } = useTranslation('auth');
  const [fullName, setFullName] = useState('');
  const [firstName, setFirstName] = useState('');
  const [lastName, setLastName] = useState('');
  const [roleKey, setRoleKey] = useState('');
  const [error, setError] = useState('');
  const [success, setSuccess] = useState(false);

  const rolesQuery = useRoleOptions();
  const completeProfile = useCompleteProfile();

  const submit = () => {
    const parsed = createProfileStepSchema(t).safeParse({ fullName, roleKey });

    if (!parsed.success) {
      setError(firstIssue(parsed));
      return;
    }

    setError('');

    completeProfile.mutate(
      {
        roleKey: parsed.data.roleKey,
        fullName: parsed.data.fullName,
        firstName: firstName.trim(),
        lastName: lastName.trim(),
      },
      {
        onSuccess: () => setSuccess(true),
        onError: (submitError) => setError(submitError?.message ?? t('profile.submitFailed')),
      },
    );
  };

  if (success) {
    return (
      <div className="mx-auto flex w-full max-w-md flex-col items-center gap-4 px-6 py-16 text-center">
        <div className="flex h-20 w-20 items-center justify-center rounded-full bg-success/10">
          <span className="material-symbols-outlined text-[42px] text-success">verified_user</span>
        </div>
        <h1 className="text-headline-md font-bold text-on-surface">{t('profile.successTitle')}</h1>
        <p className="text-body-md text-on-surface-variant">{t('profile.successBody')}</p>
        <div className="rounded-2xl border border-warning/30 bg-warning/5 p-3 text-label-md font-bold text-warning">{t('profile.pendingApproval')}</div>
        <p className="text-body-sm text-on-surface-variant">{t('profile.successAccess')}</p>
        <Link to="/" className="inline-flex h-12 items-center gap-2 rounded-2xl bg-primary px-5 text-body-sm font-bold text-primary-fg">
          <span className="material-symbols-outlined text-[20px]">cottage</span>
          {t('profile.backHome')}
        </Link>
      </div>
    );
  }

  return (
    <>
      <div className="flex flex-col w-full max-w-md mx-auto px-6">
        <div id="progressBar" className="flex items-center justify-center gap-2 pt-6">
          <span className="h-1.5 w-8 rounded-full bg-primary transition-colors" />
          <span className="h-1.5 w-8 rounded-full bg-primary transition-colors" />
          <span className="h-1.5 w-8 rounded-full bg-primary transition-colors" />
        </div>

        <div id="step-info" className="flex flex-col gap-6 animate-fade-in pt-8">
          <div className="flex flex-col items-center text-center gap-3">
            <div className="w-16 h-16 rounded-3xl bg-primary-fixed flex items-center justify-center shadow-sm">
              <span className="material-symbols-outlined text-primary text-[36px]">badge</span>
            </div>
            <div className="flex flex-col gap-1">
              <h1 className="text-headline-md font-bold text-on-surface">{t('profile.title')}</h1>
              <p className="text-body-md text-on-surface-variant">{t('profile.subtitle')}</p>
            </div>
          </div>

          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
            <div className="flex flex-col gap-2">
              <label htmlFor="firstName" className="text-label-md font-medium text-on-surface-variant">
                {t('profile.firstNameLabel')} <span className="text-error">*</span>
              </label>
              <div className="flex h-14 items-center rounded-2xl border-2 border-outline-variant/30 bg-surface-container-lowest px-4 transition-all focus-within:border-primary">
                <span className="material-symbols-outlined ml-2 text-[22px] text-outline">person</span>
                <input
                  id="firstName"
                  type="text"
                  value={firstName}
                  onChange={(event) => {
                    setFirstName(event.target.value);
                    setFullName(`${event.target.value} ${lastName}`.trim());
                  }}
                  placeholder={t('profile.firstNamePlaceholder')}
                  className="flex-1 bg-transparent text-body-lg text-on-surface outline-none placeholder:text-outline"
                />
              </div>
            </div>
            <div className="flex flex-col gap-2">
              <label htmlFor="lastName" className="text-label-md font-medium text-on-surface-variant">
                {t('profile.lastNameLabel')} <span className="text-error">*</span>
              </label>
              <div className="flex h-14 items-center rounded-2xl border-2 border-outline-variant/30 bg-surface-container-lowest px-4 transition-all focus-within:border-primary">
                <span className="material-symbols-outlined ml-2 text-[22px] text-outline">badge</span>
                <input
                  id="lastName"
                  type="text"
                  value={lastName}
                  onChange={(event) => {
                    setLastName(event.target.value);
                    setFullName(`${firstName} ${event.target.value}`.trim());
                  }}
                  placeholder={t('profile.lastNamePlaceholder')}
                  className="flex-1 bg-transparent text-body-lg text-on-surface outline-none placeholder:text-outline"
                />
              </div>
            </div>
          </div>

          <div className="flex flex-col gap-3">
            <div className="flex items-center justify-between">
              <label className="text-label-md font-medium text-on-surface-variant">
                {t('profile.roleLabel')} <span className="text-error">*</span>
              </label>
              <span className="text-label-sm text-outline">
                {rolesQuery.isPending
                  ? t('profile.rolesLoading')
                  : t('profile.rolesCount', { count: rolesQuery.roles.length })}
              </span>
            </div>

            <RoleGrid
              query={rolesQuery}
              roles={rolesQuery.roles}
              selected={roleKey}
              onSelect={setRoleKey}
            />
          </div>

          {error && <p role="alert" className="text-label-sm text-error text-center">{error}</p>}

          <button
            type="button"
            id="submitBtn"
            onClick={submit}
            disabled={completeProfile.isPending}
            className="h-14 rounded-2xl bg-primary hover:bg-primary-container text-on-primary text-title-md font-bold flex items-center justify-center gap-2 shadow-md transition-all active:scale-[0.98] disabled:opacity-50 disabled:cursor-not-allowed"
          >
            <span className="material-symbols-outlined text-[22px]">
              {completeProfile.isPending ? 'progress_activity' : 'how_to_reg'}
            </span>
            <span>{completeProfile.isPending ? t('profile.submitting') : t('profile.submit')}</span>
          </button>

          <p className="text-label-sm text-on-surface-variant text-center leading-relaxed">
            <Trans
              i18nKey="profile.terms"
              t={t}
              components={{
                terms: <Link to="/terms" className="text-primary font-medium hover:underline" />,
                privacy: <Link to="/privacy" className="text-primary font-medium hover:underline" />,
              }}
            />
          </p>
        </div>
      </div>
    </>
  );
};

export default CompleteProfilePage;
