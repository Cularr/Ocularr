import React, { useCallback, useEffect, useMemo } from 'react';
import {
  MANUAL_EDITION_PROFILE_ID,
  useEditionProfilesData,
} from 'Settings/Profiles/Edition/useEditionProfiles';
import { EnhancedSelectInputChanged } from 'typings/inputs';
import sortByProp from 'Utilities/Array/sortByProp';
import translate from 'Utilities/String/translate';
import EnhancedSelectInput, {
  EnhancedSelectInputProps,
  EnhancedSelectInputValue,
} from './EnhancedSelectInput';

export interface EditionProfileSelectInputProps
  extends Omit<
    EnhancedSelectInputProps<
      EnhancedSelectInputValue<number | string>,
      number | string
    >,
    'values'
  > {
  name: string;
  includeManual?: boolean;
  includeNoChange?: boolean;
  includeNoChangeDisabled?: boolean;
}

function EditionProfileSelectInput({
  name,
  value,
  includeManual = false,
  includeNoChange = false,
  includeNoChangeDisabled = true,
  onChange,
  ...otherProps
}: EditionProfileSelectInputProps) {
  const editionProfiles = useEditionProfilesData();

  const values = useMemo(() => {
    const result: EnhancedSelectInputValue<number | string>[] = [
      ...editionProfiles,
    ]
      .sort(sortByProp('name'))
      .map((profile) => ({ key: profile.id, value: profile.name }));

    if (includeManual) {
      result.unshift({
        key: MANUAL_EDITION_PROFILE_ID,
        value: translate('Manual'),
      });
    }

    if (includeNoChange) {
      result.unshift({
        key: 'noChange',
        value: translate('NoChange'),
        isDisabled: includeNoChangeDisabled,
      });
    }

    return result;
  }, [
    editionProfiles,
    includeManual,
    includeNoChange,
    includeNoChangeDisabled,
  ]);

  const handleChange = useCallback(
    ({ value }: EnhancedSelectInputChanged<string | number>) => {
      onChange({ name, value });
    },
    [name, onChange]
  );

  useEffect(() => {
    if (editionProfiles.length && !values.some(({ key }) => key === value)) {
      onChange({
        name,
        value: Math.min(...editionProfiles.map(({ id }) => id)),
      });
    }
  }, [name, value, values, editionProfiles, onChange]);

  return (
    <EnhancedSelectInput
      {...otherProps}
      name={name}
      value={value}
      values={values}
      onChange={handleChange}
    />
  );
}

export default EditionProfileSelectInput;
