import React from 'react';
import monitorOptions from 'Utilities/Series/monitorOptions';
import translate from 'Utilities/String/translate';
import EnhancedSelectInput, {
  EnhancedSelectInputProps,
  EnhancedSelectInputValue,
} from './EnhancedSelectInput';

export interface MonitorWorksSelectInputProps
  extends Omit<
    EnhancedSelectInputProps<EnhancedSelectInputValue<string>, string>,
    'values'
  > {
  includeNoChange?: boolean;
  includeMixed?: boolean;
  includeUnmonitorHiddenEditions?: boolean;
}

function MonitorWorksSelectInput(props: MonitorWorksSelectInputProps) {
  const {
    includeNoChange = false,
    includeMixed = false,
    includeUnmonitorHiddenEditions = false,
    ...otherProps
  } = props;

  const values: EnhancedSelectInputValue<string>[] = [...monitorOptions];

  if (includeUnmonitorHiddenEditions) {
    values.splice(
      values.findIndex(({ key }) => key === 'none'),
      0,
      {
        key: 'unmonitorHiddenEditions',
        get value() {
          return translate('UnmonitorHiddenEditions');
        },
      }
    );
  }

  if (includeNoChange) {
    values.unshift({
      key: 'noChange',
      get value() {
        return translate('NoChange');
      },
      isDisabled: true,
    });
  }

  if (includeMixed) {
    values.unshift({
      key: 'mixed',
      get value() {
        return `(${translate('Mixed')})`;
      },
      isDisabled: true,
    });
  }

  return <EnhancedSelectInput {...otherProps} values={values} />;
}

export default MonitorWorksSelectInput;
