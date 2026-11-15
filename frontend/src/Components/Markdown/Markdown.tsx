import classNames from 'classnames';
import React from 'react';
import ReactMarkdown, { Components } from 'react-markdown';
import Link from 'Components/Link/Link';
import styles from './Markdown.module.css';

interface MarkdownProps {
  className?: string;
  data?: string;
  showLinks?: boolean;
}

const components: Components = {
  a: ({ href, children }) => <Link to={href}>{children}</Link>,
};

function Markdown({ className, data, showLinks = true }: MarkdownProps) {
  return (
    <div className={classNames(styles.markdown, className)}>
      <ReactMarkdown
        components={components}
        disallowedElements={showLinks ? undefined : ['a']}
        unwrapDisallowed={true}
      >
        {data}
      </ReactMarkdown>
    </div>
  );
}

export default Markdown;
