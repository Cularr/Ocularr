import React, { useMemo } from 'react';
import * as orders from 'Utilities/Series/orders';
import translate from 'Utilities/String/translate';
import EnhancedSelectInput, {
  EnhancedSelectInputProps,
  EnhancedSelectInputValue,
} from './EnhancedSelectInput';
import OrderSelectInputOption from './OrderSelectInputOption';
import OrderSelectInputSelectedValue from './OrderSelectInputSelectedValue';

export interface OrderSelectInputProps
  extends Omit<
    EnhancedSelectInputProps<EnhancedSelectInputValue<string>, string>,
    'values'
  > {
  includeNoChange?: boolean;
  includeNoChangeDisabled?: boolean;
  includeMixed?: boolean;
}

export interface IOrderOption {
  key: string;
  value: string;
  format?: string;
  isDisabled?: boolean;
}

const orderingOptions: IOrderOption[] = [
  {
    key: orders.HIERARCHICAL,
    value: 'Hierarchical',
    get format() {
      return translate('HierarchicalChapterTypeFormat', {
        format: 'Vol01 Ch05',
      });
    },
  },
  {
    key: orders.CHRONOLOGICAL,
    value: 'Chronological / Date',
    get format() {
      return translate('ChronologicalChapterTypeFormat', {
        format: '2020-05-25',
      });
    },
  },
  {
    key: orders.SEQUENTIAL,
    value: 'Sequential / Absolute',
    get format() {
      return translate('SequentialChapterTypeFormat', { format: '005' });
    },
  },
];

function OrderSelectInput(props: OrderSelectInputProps) {
  const {
    includeNoChange = false,
    includeNoChangeDisabled = true,
    includeMixed = false,
  } = props;

  const values = useMemo(() => {
    const result = [...orderingOptions];

    if (includeNoChange) {
      result.unshift({
        key: 'noChange',
        value: translate('NoChange'),
        isDisabled: includeNoChangeDisabled,
      });
    }

    if (includeMixed) {
      result.unshift({
        key: 'mixed',
        value: `(${translate('Mixed')})`,
        isDisabled: true,
      });
    }

    return result;
  }, [includeNoChange, includeNoChangeDisabled, includeMixed]);

  return (
    <EnhancedSelectInput
      {...props}
      values={values}
      optionComponent={OrderSelectInputOption}
      selectedValueComponent={OrderSelectInputSelectedValue}
    />
  );
}

export default OrderSelectInput;
