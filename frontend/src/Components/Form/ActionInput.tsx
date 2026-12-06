import React, { useCallback, useEffect, useRef } from 'react';
import SpinnerErrorButton from 'Components/Link/SpinnerErrorButton';
import usePrevious from 'Helpers/Hooks/usePrevious';
import { InputOnChange } from 'typings/inputs';
import { getValidationFailures } from 'Utilities/selectSettings';
import translate from 'Utilities/String/translate';
import { useFormInputGroup } from './FormInputGroupContext';
import useProviderAction from './useProviderAction';

export interface ActionInputProps {
  id?: string;
  name: string;
  placeholder?: string;
  provider: string;
  providerData: Record<string, unknown>;
  section?: string;
  onChange: InputOnChange<unknown>;
}

function ActionInput({
  id,
  name,
  placeholder,
  provider,
  providerData,
  section,
  onChange,
}: ActionInputProps) {
  const formInputActions = useFormInputGroup();
  const containerRef = useRef<HTMLDivElement>(null);

  const { isRunning, result, error, runAction } = useProviderAction({
    name,
    provider,
    providerData,
    section,
  });

  const previousIsRunning = usePrevious(isRunning);

  const handlePress = useCallback(() => {
    containerRef.current?.focus({ preventScroll: true });
    runAction();
  }, [runAction]);

  useEffect(() => {
    if (
      previousIsRunning &&
      !isRunning &&
      document.activeElement === containerRef.current
    ) {
      containerRef.current?.querySelector('button')?.focus({
        preventScroll: true,
      });
    }
  }, [isRunning, previousIsRunning]);

  useEffect(() => {
    if (!result) {
      return;
    }

    Object.keys(result).forEach((key) => {
      onChange({ name: key, value: result[key] });
    });
  }, [result, onChange]);

  useEffect(() => {
    const validationFailures = getValidationFailures(error);

    formInputActions?.setClientErrors(validationFailures?.errors ?? []);
    formInputActions?.setClientWarnings(validationFailures?.warnings ?? []);
  }, [name, error, formInputActions]);

  return (
    <div ref={containerRef} tabIndex={-1}>
      <SpinnerErrorButton
        id={id}
        aria-describedby={formInputActions?.describedBy}
        aria-invalid={formInputActions?.hasError || undefined}
        isSpinning={isRunning}
        error={error}
        onPress={handlePress}
      >
        {placeholder || translate('Run')}
      </SpinnerErrorButton>
    </div>
  );
}

export default ActionInput;
