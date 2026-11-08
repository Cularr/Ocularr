import React from 'react';
import HintedSelectInputSelectedValue from './HintedSelectInputSelectedValue';
import { IOrderOption } from './OrderSelectInput';

interface OrderSelectInputOptionProps {
  selectedValue: string;
  values: IOrderOption[];
  format: string;
}

function OrderSelectInputSelectedValue(props: OrderSelectInputOptionProps) {
  const { selectedValue, values, ...otherProps } = props;
  const format = values.find((v) => v.key === selectedValue)?.format;

  return (
    <HintedSelectInputSelectedValue
      {...otherProps}
      selectedValue={selectedValue}
      values={values}
      hint={format}
    />
  );
}

export default OrderSelectInputSelectedValue;
